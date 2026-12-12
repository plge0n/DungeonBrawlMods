using System;
using System.Collections.Generic;
using System.Linq;
using DBModKit;
using UnityEngine;

namespace Hextech
{
    // 一局里的海克斯：什么时候弹、选中后怎么生效、释放时和击杀时的触发效果、休息时打开锻造、敌人海克斯、重试波次时的存取。
    // 进战斗时握手不允许就本局不开；中途降级暂停三选一，已选的照常生效。
    // 联机时游戏不能暂停，三选一只在休息阶段弹；敌人海克斯以房主为准（怪物在房主那边生成），房主通过大厅数据公布敌人拿到的卡
    internal static class Engine
    {
        private const string EnemyKey = "dbmods.hextech.enemy";
        // 等游戏自己的遗物选择先弹出来，界面空闲这么久之后才弹
        private const float IdleDelay = 1.5f;
        // 开局那次：看到游戏的开局遗物（或第一波开打、或进战斗这么久）之后才弹，避免抢在开场界面前面
        private const float OpeningFallback = 15f;

        // 本局状态。重试波次时整份存取，所以只放可以直接复制的东西
        private sealed class Run
        {
            public int Seed;
            public List<Card> Picks = new List<Card>();
            public int Round;
            public int Rounds;
            // 开局定下，之后只读；快照可以共用同一个数组。
            public int[] TargetWaves = Array.Empty<int>();
            public int LastOfferRest;
            public int RefreshLeft;
            public int RefreshIndex;
            public int Prisms;
            public bool Pending;
            public List<string> Shown = new List<string>();
            // 欠的属性锻造（休息时依次打开）、本波"淘金"已经给了几次
            public List<ForgeTier> Forges = new List<ForgeTier>();
            public int WaveForges;
            // 无限循环往复：击杀累加的技能急速、普通敌人击杀计数
            public int InfiniteBonus, InfiniteKills;
            // 法力流已经加上去的生命上限、攻击、最大法力；魔宗叠了几次
            public int ManaHp, ManaAttack, ManaMp, ManamuneStacks;
            // 第二批：坦克引擎已加 / 待加的生命上限、本波果实化掉了几个、豪猪攒的伤害
            public int TankHp, TankPending, WaveFruits;
            public double PorcupineStored;
            // 敌人海克斯拿到的卡；多给刷新次数的是哪一回合
            public List<Card> EnemyPicks = new List<Card>();
            public int BonusRound = -1;
            // 第三批：额外的三选一（棱彩蛋、嬗变），排在正常回合之后弹；已经弹过几次额外的
            public List<Tier> Extra = new List<Tier>();
            public int ExtraDone;
            // 任务：击杀变异怪 / Boss 计数，完成了就不再计
            public int EggKills, UrfKills;
            public bool EggDone, UrfDone;
            // 属性互转已经加上去的力量、敏捷
            public int ConvStr, ConvAgi;
            // 第四批：不灭已经用了几次
            public int UndyingUsed;

            public Run Clone()
            {
                var r = (Run)MemberwiseClone();
                r.Picks = new List<Card>(Picks);
                r.Shown = new List<string>(Shown);
                r.Forges = new List<ForgeTier>(Forges);
                r.EnemyPicks = new List<Card>(EnemyPicks);
                r.Extra = new List<Tier>(Extra);
                return r;
            }
        }

        private static ModContext mod;
        private static Run run = new Run();
        private static Run checkpoint;
        private static System.Action checkpointThunderUndo, restoreAutoCast;
        private static bool reverted, checkpointReverted, checkpointPassive;
        // 专属技能暂不支持（没有参数的被动等）时 profile 为 null，只抽通用卡
        private static SkillProfile profile;
        private static HeroSkill heroSkill;
        private static bool started, disabled, blocked;
        private static string pauseReason;
        // 客户端：房主公布的敌人海克斯（上次读到的原文）、下次读的时间
        private static string hostEnemy;
        private static float hostEnemyAt;
        private static float openAt, battleStart, forgeAt;
        private static bool sawGameChoice, waveStarted, inWave;
        private static float[] appliedPassive;
        private static bool splashSet, ammoSet, formsSet;
        // 兴奋：限时攻速是否加着、到什么时候
        private static bool excitedOn;
        private static float excitedUntil, tankAt;

        public static IReadOnlyList<Card> Picks => run.Picks;
        public static IReadOnlyList<Card> EnemyPicks => run.EnemyPicks;
        public static SkillProfile Profile => profile;
        public static HeroSkill HeroSkill => heroSkill;
        public static bool Active => Plugin.Enabled.Value && !disabled && started;

        // 敌人海克斯由自己决定：单人，或者联机的房主（客户端跟房主走）
        private static bool OwnEnemy => Game.IsHost;

        // 本局有敌人海克斯：自己决定时看自己的设置，客户端看房主公布的
        private static bool EnemyOn => OwnEnemy ? Plugin.EnemyAugments.Value : hostEnemy != null && hostEnemy.StartsWith("1");

        public static void Attach(ModContext ctx)
        {
            mod = ctx;
            mod.OnBattleStarted(Reset);
            mod.OnBattleEnded(() =>
            {
                Hud.RemoveAll();
                checkpointThunderUndo = restoreAutoCast = null;
                Batch3.Reset();
                Triggers.Clear(revert: false);
                appliedPassive = null;
                profile = null;
                started = false;
                excitedOn = false;
                ClearState();
                LobbySync.Clear(EnemyKey);
            });
            mod.OnGameEvent(OnEvent);
            mod.OnSkillCast(Triggers.OnCast);
            mod.OnSkillCast(OnAnyCast);
            mod.OnHit(Triggers.OnHit);
            mod.OnHit(Batch3.OnHit);
            mod.OnAutoCastSwitchedOff(Batch3.SwitchedOff);
            mod.OnHit(Batch4.OnHit);
            mod.OnLethalDamage(d => Active && Batch4.OnLethal(d));
            mod.OnCheckpointSaved(() =>
            {
                checkpoint = run.Clone();
                checkpointReverted = reverted;
                checkpointPassive = appliedPassive != null;
                checkpointThunderUndo = ThunderCheckpoint.Capture(mod);
                restoreAutoCast = Batch3.CaptureAutoCast();
            });
            mod.OnCheckpointRestored(Restore);
            mod.OnUpdate(Tick);
            Team.Attach(ctx);
        }

        private static void Reset()
        {
            int total = Game.TotalWaves;
            var relics = Game.RelicWaves;
            int rounds = RoundPlan.RoundCount(Plugin.Rounds.Value, total);
            run = new Run
            {
                Seed = UnityEngine.Random.Range(1, int.MaxValue),
                RefreshLeft = Plugin.Refreshes.Value,
                Pending = true,
                Rounds = rounds,
                TargetWaves = RoundPlan.TargetWaves(rounds, total, relics),
            };
            mod.RunLog.Info("时机", "海克斯回合", ("总波数", total), ("次数", run.Rounds),
                ("遗物回合", string.Join(",", relics)), ("目标波次", string.Join(",", run.TargetWaves)));
            checkpoint = null;
            checkpointThunderUndo = restoreAutoCast = null;
            profile = null;
            heroSkill = null;
            started = disabled = blocked = reverted = false;
            pauseReason = null;
            hostEnemy = null;
            hostEnemyAt = 0f;
            appliedPassive = null;
            battleStart = Time.unscaledTime;
            openAt = battleStart + IdleDelay;
            forgeAt = 0f;
            excitedOn = false;
            sawGameChoice = waveStarted = inWave = false;
            mod.ClearSkillTunes();
            ClearState();
            Triggers.Clear(revert: false);
            Team.Reset();
            Batch3.Reset();
            Batch4.Reset();
        }

        // 持续状态（溅射、怪物倍率）清空：只改 ModKit 里的设置，不碰英雄
        private static void ClearState()
        {
            if (splashSet) mod.SetSoulSplash(null);
            if (ammoSet) mod.SetShotgunAmmo(null);
            if (formsSet)
            {
                mod.SetBiteGrowth(1f);
                mod.SetBombRange(1f);
                mod.SetThunderOrbs(0);
            }
            splashSet = ammoSet = formsSet = false;
            mod.SetEnemyBoost(1f, 1f, 1f);
        }

        private static void Tick()
        {
            var player = Game.LocalPlayer;
            if (player == null) return;
            if (disabled) return;
            if (!Plugin.Enabled.Value)
            {
                // 战斗中关掉总开关：本局停用（加过的属性只撤销一次）
                disabled = true;
                RevertAll();
                mod.RunLog.Info("开关", "总开关关闭，本局停用");
                return;
            }
            if (!started && !Multiplayer.GameplayAllowed)
            {
                // 进战斗时联机握手就不允许：本局不开（ModKit 已经提示过"改玩法的内容本局停用"）
                disabled = true;
                mod.RunLog.Info("联机", "联机握手不允许改玩法的内容，本局不开", ("说明", Multiplayer.Status));
                return;
            }
            UpdateOfferPause();
            if (ChoicePanel.IsBusy) sawGameChoice = true;
            if (!started)
            {
                // 刚进战斗时英雄可能还没生成完，等一会儿；3 秒后还查不到专属技能就只抽通用卡
                if (player.HeroSkill == null && Time.unscaledTime - battleStart < 3f) return;
                Start(player);
            }

            Triggers.Tick(player);
            Team.Tick(player, inWave);
            Batch3.Tick(player, inWave);
            Batch4.Tick(player);
            TickHostEnemy();
            TickOffer();
            TickForge();
            TickMana(player);
            TickConvert(player);
            TickBatch2(player);
        }

        private static void UpdateOfferPause()
        {
            if (!Active) return;
            bool shouldPause = !Multiplayer.GameplayAllowed;
            if (blocked == shouldPause) return;
            blocked = shouldPause;
            string status = Multiplayer.Status;
            pauseReason = blocked ? status : null;
            string message = blocked ? "三选一暂停" : "三选一已恢复";
            mod.RunLog.Info("联机", message, ("说明", status));
            ScreenNotice.Show($"{message}：{status}", 8f);
        }

        private static void Start(Player player)
        {
            started = true;
            var hs = player.HeroSkill;
            heroSkill = hs;
            if (hs == null || !SkillData.Supported(hs.IsActive, hs.SkillId))
            {
                mod.RunLog.Info("英雄", "专属技能没有专属卡，只抽通用卡", ("技能", hs?.Name), ("编号", hs?.SkillId), ("主动", hs?.IsActive));
                Apply();
                return;
            }
            profile = hs.IsActive
                ? SkillData.Active(hs.SkillId, hs.Name, hs.Cooldown, hs.Cost, hs.Duration, hs.Charges)
                : SkillData.Passive(hs.SkillId, hs.Name, hs.PassiveValues.ToArray());
            mod.RunLog.Info("英雄", "专属技能", ("技能", hs.Name), ("编号", hs.SkillId), ("主动", hs.IsActive),
                ("可用积木", string.Join(" ", Generator.Candidates(profile).Select(b => b.Word))));
            Apply();
        }

        // ---- 出现时机 ----
        private static void OnEvent(GameEvent e)
        {
            if (e.Kind == GameEventKind.EnemyKilled)
            {
                if (Active) OnKill(e);
                return;
            }
            if (e.Kind == GameEventKind.Damaged)
            {
                if (Active) OnDamaged(e);
                return;
            }
            if (e.Kind == GameEventKind.Revived)
            {
                if (Active) OnRevived();
                return;
            }
            if (e.Kind == GameEventKind.Died)
            {
                if (Active && Picked("divebomb") && Game.LocalPlayer is Player dead) Batch3.DiveBomb(dead);
                return;
            }
            if (e.Kind == GameEventKind.TeammateLevelUp)
            {
                if (Active && Game.LocalPlayer is Player self) Team.OnTeammateLevelUp(self);
                return;
            }
            if (e.Kind == GameEventKind.WaveStarted || e.Kind == GameEventKind.DefenseWaveStarted)
            {
                Batch4.OnWaveStarted();
                waveStarted = inWave = true;
                run.WaveForges = run.WaveFruits = 0;
            }
            if (e.Kind != GameEventKind.WaveEnded && e.Kind != GameEventKind.DefenseWaveEnded) return;
            inWave = false;
            forgeAt = Time.unscaledTime + IdleDelay;
            // 游戏随后拍重试快照：限时加成撤掉、攒着的生命上限先加上
            var me = Game.LocalPlayer;
            if (me != null)
            {
                StopExcited(me);
                FlushTank(me);
                if (Active) Team.OnWaveEnded(me);
                Batch4.OnWaveEnded(me);
            }
            if (e.Kind == GameEventKind.DefenseWaveEnded) return;
            // 休息阶段：限时加成提前结束（游戏随后拍重试快照，快照里不能带着加成）
            Triggers.Clear(revert: true);
            UpdateOfferPause();
            ScheduleRestOffer(Game.Wave);
        }

        // 进战斗那一刻波次表可能还没就绪（例如联机进别人的房间），第一次正常回合之前按当前波次表重算
        private static void RefreshPlan()
        {
            if (run.Round > 1 || run.LastOfferRest != 0) return;
            int total = Game.TotalWaves;
            if (total <= 1) return;
            var relics = Game.RelicWaves;
            int rounds = RoundPlan.RoundCount(Plugin.Rounds.Value, total);
            var targets = RoundPlan.TargetWaves(rounds, total, relics);
            if (rounds == run.Rounds && targets.SequenceEqual(run.TargetWaves)) return;
            run.Rounds = rounds;
            run.TargetWaves = targets;
            mod.RunLog.Info("时机", "海克斯回合（重算）", ("总波数", total), ("次数", run.Rounds),
                ("遗物回合", string.Join(",", relics)), ("目标波次", string.Join(",", run.TargetWaves)));
        }

        private static void ScheduleRestOffer(int wave)
        {
            RefreshPlan();
            int completed = Math.Max(0, run.Round - 1);
            bool scheduled = false;
            string reason;
            if (disabled || !Plugin.Enabled.Value || (!started && !Multiplayer.GameplayAllowed)) reason = "本局停用";
            else if (blocked) reason = "联机暂停";
            else if (run.Round == 0) reason = "开局回合尚未完成";
            else if (run.Pending)
            {
                run.LastOfferRest = wave;
                reason = "已有正常回合待弹";
            }
            else if (RoundPlan.HasDueOffer(run.TargetWaves, wave, completed, run.LastOfferRest))
            {
                scheduled = run.Pending = true;
                run.LastOfferRest = wave;
                openAt = Time.unscaledTime + IdleDelay;
                reason = "有已到达的目标回合待补";
            }
            else reason = run.LastOfferRest == wave ? "本次休息已安排过" : "没有到期的目标回合";
            mod.RunLog.Info("时机", "波次结束", ("当前波次", wave), ("目标波次", string.Join(",", run.TargetWaves)),
                ("已完成正常回合", completed), ("暂停", blocked), ("本次安排三选一", scheduled), ("原因", reason));
        }

        private static void TickOffer()
        {
            if (blocked || !Due()) return;
            // 正常回合优先，没有正常回合在等时才弹额外的
            bool extra = !run.Pending;
            run.Pending = false;
            Offer(extra);
        }

        // 加一次额外的三选一（棱彩蛋、嬗变）：不占回合，正常回合之后弹
        private static void QueueExtra(Tier tier, string why)
        {
            run.Extra.Add(tier);
            openAt = Mathf.Max(openAt, Time.unscaledTime + IdleDelay);
            mod.RunLog.Info("三选一", "额外的三选一", ("来源", why), ("品质", TierName(tier)));
        }

        // 该弹出了：界面空闲够久；开局那次还要等开场界面和开局遗物出现过
        private static bool Due()
        {
            if (!run.Pending && run.Extra.Count == 0) return false;
            float now = Time.unscaledTime;
            if (ChoicePanel.IsBusy)
            {
                openAt = now + IdleDelay;
                return false;
            }
            // 开局沿用原来的时机。后续正常回合和额外选择都只在休息阶段弹。
            // 防守只有开局选择和嬗变的立即追加，没有普通休息。
            if (inWave && !Game.IsDefense && (!Game.IsSolo || !run.Pending || run.Round != 0))
            {
                openAt = now + IdleDelay;
                return false;
            }
            if (run.Round == 0 && !sawGameChoice && !waveStarted && now - battleStart < OpeningFallback) return false;
            return now >= openAt;
        }

        public static int QualityColor(Tier t) => t == Tier.Silver ? 2 : t == Tier.Gold ? 3 : 4;

        public static string TierName(Tier t) => t == Tier.Silver ? "银" : t == Tier.Gold ? "金" : "棱彩";

        private static bool AvailableInMode(string id)
        {
            if (!Game.IsDefense) return true;
            if (!GameEvents.DefenseWaveEventsAvailable &&
                (id == "excited" || id == "slowcook" || id == "fruitify" || id == "tank" ||
                 id == "vengeance" || id == "clothesline" || id == "stillhere" || id == "undying")) return false;
            if (id == "oath" && Team.NeedsCarryChoice) return false;
            // 连续波次没有商店休息，不能兑付锻造、额外选择或休息奖励。
            switch (id)
            {
                case "stats": case "stats3": case "goldrush": case "egg": case "urf":
                case "juicebox": case "patron": case "allin": return false;
                default: return true;
            }
        }

        private static bool Picked(string augmentId) => run.Picks.Any(c => c.Augment?.Id == augmentId);

        public static bool Has(string augmentId) => Active && Picked(augmentId);

        public static bool InWave => inWave;

        // 不灭：还有次数就用掉一次（次数跟着重试波次还原）
        public static bool TryUseUndying(int charges, out int left)
        {
            left = charges - run.UndyingUsed;
            if (left <= 0) return false;
            run.UndyingUsed++;
            left--;
            return true;
        }

        // 海克斯三选一在等着弹（Team 的供养选择要让它先）
        public static bool OfferPending => (run.Pending || run.Extra.Count > 0) && !blocked;

        // 已经拿到这个系列的第几档（0 = 没拿）
        private static int SeriesRank(string series) => Best(series)?.Rank ?? 0;

        private static Augment Best(string series)
            => run.Picks.Select(c => c.Augment).Where(a => a?.Series == series).OrderByDescending(a => a.Rank).FirstOrDefault();

        public static string IconFor(Card card) => card.Augment?.IconPath ?? heroSkill?.IconPath ?? "Bundles/UI/Icon/Shop/forging_epic";

        // 一次三张：有专属卡的英雄"专属 2 + 通用 1"（招牌卡有一半机会占一个专属位），其他英雄 3 张通用卡
        private static List<Card> Draw(Tier tier, System.Random rng)
        {
            var cards = new List<Card>();
            if (profile != null)
            {
                var ids = SkillIds().ToList();
                var signature = Augments.All.Where(a => a.Pool == AugmentPool.Signature && a.Tier == tier && ids.Contains(a.SkillId)
                    && !Picked(a.Id) && (a.Series == null || a.Rank > SeriesRank(a.Series)) && !run.Shown.Contains("a:" + a.Id) && (a.Available == null || a.Available())).ToList();
                if (signature.Count > 0 && rng.NextDouble() < 0.7) cards.Add(signature[rng.Next(signature.Count)].ToCard());
                // 积木少的技能刷新几次后会凑出同名的卡（数值不同），同名的只留一张，空位给通用卡
                foreach (var c in Generator.Offer(profile, tier, 2 - cards.Count, rng, run.Shown))
                    if (cards.All(x => x.Name != c.Name)) cards.Add(c);
            }
            int general = 3 - cards.Count;
            // 队友卡只在房间里有队友时出现
            var pool = Augments.All.Where(a => a.Pool == AugmentPool.General && AvailableInMode(a.Id) && a.Tier == tier && !Picked(a.Id)
                && (a.Requires == null || a.Requires.Any(Picked)) && (!a.Team || Team.HasTeammates)
                && (!a.NeedsAutoCast || profile?.Active == true && SkillInfo.Get(profile.SkillId)?.CanAutoCast == true)
                && (!a.NeedsLethalGuard || Combat.LethalGuardAvailable)).ToList();
            var fresh = pool.Where(a => !run.Shown.Contains("a:" + a.Id)).ToList();
            int heroId = Game.LocalPlayer?.HeroId ?? -1;
            cards.AddRange(Augments.Draw(fresh.Count >= general ? fresh : pool, heroId, general, rng).Select(a => a.ToCard()));
            return cards;
        }

        private static void Offer(bool extra)
        {
            if (extra ? run.Extra.Count == 0 : run.Round >= run.Rounds) return;
            // 品质只由种子和回合决定，刷新不改品质；卡由种子、回合、刷新次数决定，重试波次后弹出来的和原来一样。额外的品质事先定好
            int key = extra ? 1000 + run.ExtraDone : run.Round;
            var tier = extra ? run.Extra[0] : RoundPlan.TierFor(run.Round, run.Rounds,
                new System.Random(run.Seed ^ (run.Round * 7919)), run.Prisms);
            var rng = new System.Random(run.Seed ^ (key * 7919) ^ (run.RefreshIndex * 104729 + 1));
            var cards = Draw(tier, rng);
            if (cards.Count == 0)
            {
                mod.RunLog.Warning("三选一", "没有生成出强化", ("技能", profile?.Name), ("品质", TierName(tier)));
                if (extra)
                {
                    run.Extra.RemoveAt(0);
                    run.ExtraDone++;
                }
                else run.Round++;
                return;
            }
            // 敌人海克斯：每回合多给一次刷新
            if (EnemyOn && run.BonusRound != run.Round)
            {
                run.BonusRound = run.Round;
                run.RefreshLeft++;
            }
            var options = cards.Select(c => new ChoiceOption
            {
                Name = c.Name,
                Description = string.Join("\n", c.Lines),
                IconPath = IconFor(c),
                Quality = QualityColor(tier),
            }).ToList();
            bool canRefresh = run.RefreshLeft > 0;
            if (canRefresh)
                options.Add(new ChoiceOption
                {
                    Name = $"刷新（还剩 {run.RefreshLeft} 次）",
                    Description = "换一批同品质的强化",
                    IconPath = heroSkill?.IconPath ?? "Bundles/UI/Icon/Shop/forging_epic",
                });
            string enemy = !EnemyOn ? "" : OwnEnemy ? "，敌人也会拿一张" : "，敌人海克斯跟房主走";
            string which = extra ? "额外一次" : $"第 {run.Round + 1}/{run.Rounds} 次";
            string title = $"海克斯强化{(profile != null ? " · " + profile.Name : "")}（{TierName(tier)}，{which}{enemy}）";
            if (!ChoicePanel.TryShow(title, options, i => OnPick(cards, i, tier, extra)))
            {
                // 刚好被占用了，下一帧再试（额外的还在列表里）
                if (!extra) run.Pending = true;
                return;
            }
            run.Shown.AddRange(cards.Select(c => c.Shape));
        }

        private static void OnPick(List<Card> cards, int index, Tier tier, bool extra)
        {
            if (!Active) return;
            if (index >= cards.Count)
            {
                run.RefreshLeft--;
                run.RefreshIndex++;
                // 暂停时也保留刷新请求，恢复后继续；额外回合还在列表里。
                if (!extra) run.Pending = true;
                openAt = Time.unscaledTime + 0.3f;
                mod.RunLog.Info("三选一", "刷新", ("剩余", run.RefreshLeft));
                return;
            }
            var card = cards[Mathf.Clamp(index, 0, cards.Count - 1)];
            run.Picks.Add(card);
            if (tier == Tier.Prism) run.Prisms++;
            if (extra)
            {
                run.Extra.RemoveAt(0);
                run.ExtraDone++;
            }
            else run.Round++;
            run.Shown.Clear();
            mod.RunLog.Info("三选一", "选中", ("强化", card.Name), ("品质", TierName(tier)), ("效果", string.Join("；", card.Lines)));
            var player = Game.LocalPlayer;
            if (card.Augment?.OnPick != null && player != null) card.Augment.OnPick(player);
            if (card.Augment?.Support == true) Team.OnSupportPicked();
            if (card.Augment?.Id == "transmute") QueueExtra(Tier.Gold, "嬗变：黄金");
            string notice = $"获得海克斯强化「{card.Name}」";
            // 额外的选择（棱彩蛋、嬗变）不给敌人加卡：种子按回合算，会和上一次抽到同一张
            if (OwnEnemy && Plugin.EnemyAugments.Value && !extra)
            {
                var rng = new System.Random(run.Seed ^ (run.Round * 31337));
                var pool = Augments.All.Where(a => a.Pool == AugmentPool.Enemy && a.Tier == tier).ToList();
                if (pool.Count > 0)
                {
                    var enemy = pool[rng.Next(pool.Count)].ToCard();
                    run.EnemyPicks.Add(enemy);
                    mod.RunLog.Info("敌人海克斯", "敌人获得", ("强化", enemy.Name), ("效果", string.Join("；", enemy.Lines)));
                    notice += $"\n<color=#FF6060>敌人获得海克斯「{enemy.Name}」：之后刷出的{string.Join("、", enemy.Lines)}</color>";
                }
            }
            Apply();
            PublishEnemy();
            ScreenNotice.Show(notice, 4f);
        }

        // ---- 联机的敌人海克斯：房主公布 "开关|卡,卡"，客户端照着设（客户端设的倍率 ModKit 不用，只用来显示）----
        private static void PublishEnemy()
        {
            if (!OwnEnemy || !LobbySync.InLobby) return;
            LobbySync.Publish(EnemyKey, (Plugin.EnemyAugments.Value ? "1|" : "0|") + string.Join(",", run.EnemyPicks.Select(c => c.Augment.Id)));
        }

        private static void TickHostEnemy()
        {
            if (Time.unscaledTime < hostEnemyAt) return;
            hostEnemyAt = Time.unscaledTime + 1f;
            if (OwnEnemy)
            {
                // 开局先公布开关，客户端好知道要不要多给刷新
                if (run.Round == 0) PublishEnemy();
                return;
            }
            string value = LobbySync.ReadHost(EnemyKey);
            if (value == hostEnemy) return;
            hostEnemy = value;
            // 只认敌人卡池里的编号，按房主最多能选的次数截断。
            var parts = (value ?? "").Split('|');
            var ids = parts.Length == 2 ? parts[1].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries) : new string[0];
            var picks = ids.Take(RoundPlan.MaxRounds).Select(id => Augments.All.FirstOrDefault(a => a.Pool == AugmentPool.Enemy && a.Id == id))
                .Where(a => a != null).Select(a => a.ToCard()).ToList();
            foreach (var c in picks.Skip(run.EnemyPicks.Count))
            {
                mod.RunLog.Info("敌人海克斯", "房主那边敌人获得", ("强化", c.Name), ("效果", string.Join("；", c.Lines)));
                ScreenNotice.Show($"<color=#FF6060>敌人获得海克斯「{c.Name}」（房主）：之后刷出的{string.Join("、", c.Lines)}</color>", 4f);
            }
            run.EnemyPicks = picks;
            // 自己的怪打人时按房主的攻击倍率放大（生命倍率在客户端不起作用，设了也无妨）
            ApplyState();
            Hud.Refresh();
        }

        // ---- 击杀触发（淘金、奥术公理、无限循环往复）----
        private static void OnKill(GameEvent e)
        {
            var player = Game.LocalPlayer;
            if (player == null) return;
            bool boss = e.IsBoss, elite = e.IsElite && !boss;
            if (Picked("goldrush") && run.WaveForges < Augments.GoldRushPerWave)
            {
                float chance = boss ? 1f : elite ? Augments.GoldRushElite : Augments.GoldRushNormal;
                if (UnityEngine.Random.value < chance)
                {
                    run.WaveForges++;
                    QueueForge(ForgeTier.Normal, 1);
                }
            }
            if (Picked("axiom") && (boss || elite))
            {
                foreach (var slot in player.ActiveSkills())
                {
                    // 开着的开关技能（献祭之类）不动，免得被当成"可以再按"
                    if (slot.IsToggledOn) continue;
                    if (boss) slot.ResetCooldown();
                    else slot.ReduceCooldown(slot.CooldownTotal * Augments.AxiomEliteRatio);
                }
                mod.RunLog.Debug("奥术公理", boss ? "Boss：冷却全部转好" : "变异怪：返还冷却");
            }
            // 休息阶段（波次结束后才判定的最后几只）不加：游戏马上要拍重试快照，限时攻速会被拍进去
            if (Picked("excited") && inWave)
            {
                if (!excitedOn) player.AddAttackSpeed(Augments.ExcitedSpeed);
                excitedOn = true;
                excitedUntil = Time.time + Augments.ExcitedSeconds;
            }
            if (Picked("fruitify") && (boss || elite) && run.WaveFruits < Augments.FruitPerWave
                && (boss || UnityEngine.Random.value < Augments.FruitElite) && e.Target != null)
            {
                run.WaveFruits++;
                player.DropItem(Augments.FruitItem, e.Target.Position);
            }
            if (Picked("tank")) run.TankPending += boss ? Augments.TankBoss : elite ? Augments.TankElite : Augments.TankNormal;
            if ((boss || elite) && Picked("egg") && !run.EggDone && ++run.EggKills >= Augments.EggKills)
            {
                run.EggDone = true;
                QueueExtra(Tier.Prism, "棱彩蛋");
                ScreenNotice.Show("棱彩蛋孵化了：休息时多一次棱彩海克斯选择", 3f);
            }
            if ((boss || elite) && Picked("urf") && !run.UrfDone && ++run.UrfKills >= Augments.UrfKills)
            {
                run.UrfDone = true;
                QueueForge(ForgeTier.Gold, Augments.UrfForges);
            }
            if (Picked("infinite") && run.InfiniteBonus < Augments.InfiniteMax)
            {
                int add = boss ? Augments.InfiniteBoss : elite ? Augments.InfiniteElite : ++run.InfiniteKills % Augments.InfiniteNormalKills == 0 ? 1 : 0;
                add = Math.Min(add, Augments.InfiniteMax - run.InfiniteBonus);
                if (add > 0)
                {
                    player.AddAttribute("CoolDown", add);
                    run.InfiniteBonus += add;
                }
            }
        }

        // ---- 第二批的持续效果：兴奋到时撤销、坦克引擎每秒合并一次加生命上限（每次都会同步，别每杀一只就发一次）----
        private static void TickBatch2(Player player)
        {
            if (excitedOn && Time.time >= excitedUntil) StopExcited(player);
            if (run.TankPending > 0 && Time.unscaledTime >= tankAt)
            {
                tankAt = Time.unscaledTime + 1f;
                FlushTank(player);
            }
        }

        private static void StopExcited(Player player)
        {
            if (!excitedOn) return;
            excitedOn = false;
            player.AddAttackSpeed(-Augments.ExcitedSpeed);
        }

        private static void FlushTank(Player player)
        {
            if (run.TankPending <= 0) return;
            player.AddAttribute("HP", run.TankPending);
            run.TankHp += run.TankPending;
            run.TankPending = 0;
        }

        // 坦克引擎：死亡失去一半（复活时扣）
        private static void OnRevived()
        {
            var player = Game.LocalPlayer;
            if (player == null || !Picked("tank")) return;
            FlushTank(player);
            int lose = run.TankHp / 2;
            if (lose <= 0) return;
            player.AddAttribute("HP", -lose);
            run.TankHp -= lose;
            ScreenNotice.Show($"坦克引擎：死亡失去 {lose} 点生命上限（还剩 +{run.TankHp}）", 3f);
        }

        // 豪猪：掉的血攒够生命上限的一定比例就爆一次
        private static void OnDamaged(GameEvent e)
        {
            if (!Picked("porcupine")) return;
            var player = Game.LocalPlayer;
            if (player == null || !player.CanBeCombatTarget) return;
            run.PorcupineStored += e.Amount;
            double need = player.MaxHp * Augments.PorcupineTrigger;
            if (need <= 0 || run.PorcupineStored < need) return;
            run.PorcupineStored = 0;
            player.DamageArea((float)Math.Min(float.MaxValue / 4, player.MaxHp * Augments.PorcupineDamage), player.Position, Augments.PorcupineRadius,
                "Effect/DeathExplosion", 1.5f);
        }

        // 大法师：放主动技能时，随机另一个冷却中的技能冷却 -30%
        private static void Archmage(SkillCast cast)
        {
            var player = Game.LocalPlayer;
            if (player == null) return;
            var others = player.ActiveSkills().Where(s => s.SkillId != cast.SkillId && s.CooldownRemaining > 0f && !s.IsToggledOn).ToList();
            if (others.Count == 0) return;
            var slot = others[UnityEngine.Random.Range(0, others.Count)];
            float before = slot.CooldownRemaining;
            slot.ReduceCooldown(slot.CooldownTotal * Augments.ArchmageRatio);
            mod.RunLog.Debug("大法师", "减冷却", ("技能", slot.Info?.Name), ("剩余", $"{before:0.#}→{slot.CooldownRemaining:0.#}"));
        }

        // ---- 法力流（由心及物、魔宗、左脚踩右脚）：每秒按当前的蓝、血算目标值，只补差额 ----
        private static float manaAt;

        private static void OnAnyCast(SkillCast cast)
        {
            if (cast.IsFree || !Active) return;
            if (Picked("archmage")) Archmage(cast);
            if (Game.LocalPlayer is Player me) Team.OnCast(me);
            if (!Picked("manamune") || run.ManamuneStacks >= Augments.ManamuneMaxStacks) return;
            run.ManamuneStacks++;
            if (run.ManamuneStacks == Augments.ManamuneMaxStacks) ScreenNotice.Show("魔宗叠满，变成「魔切」：攻击加成翻倍", 3f);
        }

        private static void TickMana(Player player)
        {
            if (Time.unscaledTime < manaAt || !Augments.ManaCards.Any(Picked)) return;
            manaAt = Time.unscaledTime + 1f;
            // 先算蓝（魔宗叠的 + 血转蓝），再用新的蓝算血和攻击；循环靠每秒重算逐步收敛
            int mp = (Picked("manamune") ? run.ManamuneStacks * Augments.ManamuneStack : 0)
                + (Picked("loop") ? (int)Math.Min(int.MaxValue / 4, player.MaxHp * Augments.LoopManaPerHp) : 0);
            Adjust(player, "MP", ref run.ManaMp, mp);
            long maxMana = player.MaxMana;
            int hp = Picked("mind") ? (int)Math.Min(int.MaxValue / 4, maxMana * Augments.MindToMatter) : 0;
            float attackRatio = Augments.ManamuneAttack * (run.ManamuneStacks >= Augments.ManamuneMaxStacks ? 2f : 1f);
            int attack = Picked("manamune") ? (int)Math.Min(int.MaxValue / 4, maxMana * attackRatio) : 0;
            Adjust(player, "HP", ref run.ManaHp, hp);
            Adjust(player, "Attack", ref run.ManaAttack, attack);
        }

        // 已经加了 applied，目标是 target：只加差额（变化不到 1% 不动，免得每秒都发同步）
        private static void Adjust(Player player, string key, ref int applied, int target)
        {
            int delta = target - applied;
            if (delta == 0 || Math.Abs(delta) < Math.Max(1, Math.Abs(target) / 100)) return;
            player.AddAttribute(key, delta);
            applied = target;
        }

        // ---- 属性互转：每秒按当前的力量、敏捷算目标值，只补差额（两张都拿时 0.25 × 0.25 < 1，会收敛）----
        private static float convertAt;

        private static void TickConvert(Player player)
        {
            if (Time.unscaledTime < convertAt || !Picked("agi2str") && !Picked("str2agi")) return;
            convertAt = Time.unscaledTime + 1f;
            // 读到的三围已经含着自己加的那部分，先减掉再算
            int str = player.Strength - run.ConvStr, agi = player.Agility - run.ConvAgi;
            int wantStr = Picked("agi2str") ? (int)(Math.Max(0, agi) * Augments.ConvertRatio) : 0;
            int wantAgi = Picked("str2agi") ? (int)(Math.Max(0, str) * Augments.ConvertRatio) : 0;
            int dStr = wantStr - run.ConvStr, dAgi = wantAgi - run.ConvAgi;
            if (Math.Abs(dStr) < Math.Max(1, wantStr / 100) && Math.Abs(dAgi) < Math.Max(1, wantAgi / 100)) return;
            player.AddStats(dStr, dAgi, 0, 0);
            run.ConvStr = wantStr;
            run.ConvAgi = wantAgi;
        }

        private static void RevertMana(Player player)
        {
            if (player == null) return;
            if (run.ManaHp != 0) player.AddAttribute("HP", -run.ManaHp);
            if (run.ManaAttack != 0) player.AddAttribute("Attack", -run.ManaAttack);
            if (run.ManaMp != 0) player.AddAttribute("MP", -run.ManaMp);
            run.ManaHp = run.ManaAttack = run.ManaMp = 0;
        }

        // ---- 属性锻造：攒着，休息时（三选一界面空闲、海克斯没在等着弹）依次打开 ----
        public static void QueueForge(ForgeTier tier, int count)
        {
            for (int i = 0; i < count; i++) run.Forges.Add(tier);
            mod.RunLog.Info("锻造", "攒下属性锻造", ("档次", tier), ("次数", count), ("共欠", run.Forges.Count));
            string when = inWave ? "，这波打完后打开" : "";
            ScreenNotice.Show($"获得 {count} 次{(tier == ForgeTier.Gold ? "黄金" : "")}属性锻造{when}（共 {run.Forges.Count} 次）", 2.5f);
        }

        private static void TickForge()
        {
            if (run.Forges.Count == 0 || inWave || OfferPending) return;
            float now = Time.unscaledTime;
            if (ChoicePanel.IsBusy)
            {
                forgeAt = now + IdleDelay;
                return;
            }
            if (now < forgeAt || !Forging.CanOpen) return;
            if (!Forging.Open(run.Forges[0])) return;
            run.Forges.RemoveAt(0);
            forgeAt = now + IdleDelay;
        }

        // ---- 生效 ----
        private static void Apply()
        {
            var player = Game.LocalPlayer;
            if (player == null) return;
            ApplyState();
            if (profile == null)
            {
                Hud.Refresh();
                return;
            }
            var totals = Totals.Of(profile, run.Picks);
            if (profile.Active)
            {
                var tune = new SkillTune
                {
                    Damage = totals.Damage, Cooldown = totals.Cooldown, Cost = totals.Cost * (Picked("autocast") ? Augments.AutoCastCost : 1f),
                    Duration = totals.Duration, ExtraCharges = totals.Charges,
                };
                string tip = Hud.TooltipText(run.Picks);
                foreach (int id in SkillIds())
                {
                    mod.TuneSkill(id, tune);
                    mod.SetSkillTooltip(id, tip);
                }
            }
            else if (appliedPassive == null || !appliedPassive.SequenceEqual(totals.PassiveValues))
            {
                if (player.SetPassiveValues(profile.SkillId, totals.PassiveValues)) appliedPassive = totals.PassiveValues;
            }
            Triggers.Rebuild(profile, run.Picks);
            Hud.Refresh();
        }

        // 持续的状态：按已选的卡重新设置，可以反复调用（重试波次后也走这里）
        private static void ApplyState()
        {
            var splash = Best("bonk")?.Splash;
            if (splash != null || splashSet)
            {
                // 相同设置 ModKit 只是覆盖，重复调用无妨
                mod.SetSoulSplash(splash);
                splashSet = splash != null;
            }
            var ammo = Best("cannon")?.Ammo;
            if (ammo != null || ammoSet)
            {
                if (ammo == null) mod.SetShotgunAmmo(null);
                else mod.SetShotgunAmmo(() => Game.LocalPlayer is Player p ? ammo.MaxFor(p) : Shotgun.BaseMax, ammo.Dash);
                ammoSet = ammo != null;
            }
            // 第五批招牌：撕咬成长、炸弹范围、雷球上限
            float bite = Best("bite")?.BiteGrowth ?? 1f, bomb = Best("bomb")?.BombRange ?? 1f;
            int orbs = Best("thunder")?.ThunderOrbs ?? 0;
            if (bite > 1f || bomb > 1f || orbs > 0 || formsSet)
            {
                mod.SetBiteGrowth(bite);
                mod.SetBombRange(bomb);
                mod.SetThunderOrbs(orbs);
                formsSet = bite > 1f || bomb > 1f || orbs > 0;
            }
            float hp = 1f, attack = 1f;
            foreach (var c in run.EnemyPicks)
            {
                hp *= c.Augment.EnemyHp;
                attack *= c.Augment.EnemyAttack;
            }
            mod.SetEnemyBoost(hp, attack);
        }

        // 篮球巨星的花式扣篮在拿到"鸡舞"卡牌后会被换成真·鸡舞（515），强化跟着走
        public static IEnumerable<int> SkillIds()
        {
            if (profile == null || !profile.Active) yield break;
            yield return profile.SkillId;
            if (profile.SkillId == 509) yield return 515;
        }

        // 卸载（热重载）时：技能调整由 ModContext 自动撤销，这里撤销被动数值和限时加成
        public static void Unload()
        {
            RevertAll();
            LobbySync.Clear(EnemyKey);
        }

        private static void RevertAll()
        {
            if (reverted) return;
            reverted = true;
            var me = Game.LocalPlayer;
            if (me != null)
            {
                foreach (var c in run.Picks) c.Augment?.Revert?.Invoke(me);
                if (run.InfiniteBonus > 0) me.AddAttribute("CoolDown", -run.InfiniteBonus);
                RevertMana(me);
                if (run.ConvStr != 0 || run.ConvAgi != 0) me.AddStats(-run.ConvStr, -run.ConvAgi, 0, 0);
                Batch3.Revert();
                Batch4.Revert(me);
                run.ConvStr = run.ConvAgi = 0;
                StopExcited(me);
                if (run.TankHp > 0) me.AddAttribute("HP", -run.TankHp);
                Team.Revert(me);
            }
            run.InfiniteBonus = run.TankHp = run.TankPending = 0;
            run.Forges.Clear();
            ClearState();
            mod.ClearSkillTunes();
            foreach (int id in SkillIds()) mod.SetSkillTooltip(id, null);
            Triggers.Clear(revert: true);
            // 房主撤销了：敌人海克斯也不算了，别让客户端继续显示、多给刷新
            if (OwnEnemy) LobbySync.Clear(EnemyKey);
            var player = Game.LocalPlayer;
            if (player != null && profile != null && !profile.Active && appliedPassive != null)
                player.SetPassiveValues(profile.SkillId, profile.BaseValues);
            appliedPassive = null;
            Hud.Refresh();
        }

        // 重试波次：游戏已经把英雄、技能实例还原到快照（被动数值、限时加成也跟着回去了），这里还原自己的记录再重新生效
        private static void Restore()
        {
            if (checkpoint == null) return;
            run = checkpoint.Clone();
            reverted = checkpointReverted;
            // 原生重试直接回到休息阶段，没有 WaveEnded。先等原生遗物界面，再按原队列弹出。
            inWave = false;
            openAt = forgeAt = Time.unscaledTime + IdleDelay;
            Triggers.Clear(revert: false);
            // 原生写回技能实例及自动释放标志。清理当前波的临时状态后，恢复保存时的归属。
            Batch3.Reset();
            restoreAutoCast?.Invoke();
            Batch4.Reset();
            excitedOn = false;
            // 原生已经写回强化后的上限。两条路径都先还原，开启时再由 Apply 按快照卡牌注册。
            checkpointThunderUndo?.Invoke();
            if (disabled || !Plugin.Enabled.Value || reverted)
            {
                disabled = true;
                // 关开关前的快照会把已撤销的属性带回来，关开关后拍的则不能再扣。
                if (checkpointPassive && profile != null) appliedPassive = profile.BaseValues;
                RevertAll();
                return;
            }
            appliedPassive = null;
            mod.RunLog.Info("重试波次", "还原", ("已选", run.Picks.Count), ("待弹", run.Pending));
            Apply();
        }

        // ---- 列出已选 ----
        public static string Summary()
        {
            string head = profile != null ? $"海克斯强化 · {profile.Name}" : "海克斯强化";
            if (run.Picks.Count == 0) head += "：还没有选择。";
            var lines = run.Picks.Select(c => $"{c.Name}（{TierName(c.Tier)}）：{string.Join("；", c.Lines)}").ToList();
            if (blocked) lines.Insert(0, $"三选一暂停：{pauseReason}");
            if (run.InfiniteBonus > 0) lines.Add($"无限循环往复：击杀已累计技能急速 +{run.InfiniteBonus}");
            if (run.Forges.Count > 0) lines.Add($"还有 {run.Forges.Count} 次属性锻造，休息时打开");
            if (Team.Carry != null) lines.Add($"正在供养：{Team.Carry.Name}");
            if (Picked("egg") && !run.EggDone) lines.Add($"棱彩蛋：已击杀 {run.EggKills}/{Augments.EggKills} 只变异怪或 Boss");
            if (Picked("undying")) lines.Add($"不灭：本局还剩 {Math.Max(0, Batch4.UndyingCharges - run.UndyingUsed)} 次");
            if (Picked("urf") && !run.UrfDone) lines.Add($"乌尔夫的勇士：已击杀 {run.UrfKills}/{Augments.UrfKills} 只变异怪或 Boss");
            lines.AddRange(run.EnemyPicks.Select(c => $"<color=#FF6060>敌人·{c.Name}：{string.Join("；", c.Lines)}</color>"));
            return lines.Count == 0 ? head : head + "\n" + string.Join("\n", lines);
        }
    }
}
