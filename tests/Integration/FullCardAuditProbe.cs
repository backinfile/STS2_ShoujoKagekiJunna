using MegaCrit.Sts2.Core.Localization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using BaseLib.Utils.Attributes;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKageki.Core.V1;
using ShoujoKagekiJunna.Combat;
using ShoujoKagekiJunna.Models;

namespace JunnaIntegration;

public sealed class FullCardAuditCommand : AbstractConsoleCmd
{
    public static void Initialize()
    {
        ModHelper.SubscribeForCombatStateHooks("JunnaFullCardAudit",
            _ => [ModelDb.GetById<AuditObserver>(ModelDb.GetId<AuditObserver>())]);
        long last = 0;
        var tree = (SceneTree)Engine.GetMainLoop();
        tree.ProcessFrame += () =>
        {
            if (_prepared == null || System.Environment.TickCount64 - last < 100) return;
            last = System.Environment.TickCount64;
            _prepared.WriteReadiness();
        };
    }
    private static AuditScenario? _prepared;
    public override string CmdName => "junna_full_audit";
    public override string Args => "check [id ...] [run=<id>] | combos [id ...] [run=<id>] | prepare <id> [upgrade] | inspect";
    public override string Description => "Verify each current card and prepare legal-action recordings.";
    public override bool IsNetworked => false;
    public override CmdResult Process(Player? player, string[] args)
    {
        if (player?.PlayerCombatState == null) return new(false, "Combat required");
        return new(Run(player, args), true, "Per-card audit started");
    }
    private static async Task Run(Player player, string[] args)
    {
        Directory.CreateDirectory(AuditScenario.Output);
        if (args.FirstOrDefault() == "prepare")
        {
            _prepared = new(player, CardCatalog.Get(args[1]), args.Contains("upgrade"), "normal");
            await _prepared.Prepare(recording: true);
            return;
        }
        if (args.FirstOrDefault() == "inspect")
        {
            _prepared!.CheckResult();
            _prepared.Save("video-result");
            return;
        }
        string runId = args.LastOrDefault()?.StartsWith("run=", StringComparison.Ordinal) == true
            ? args[^1]["run=".Length..] : Guid.NewGuid().ToString("N");
        if (!Guid.TryParseExact(runId, "N", out _)) throw new ArgumentException("Invalid audit run ID");
        var requested = args.Skip(1).Where(arg => arg != "run=" + runId).ToHashSet(StringComparer.Ordinal);
        var definitions = AuditExpectations.Cards.Where(card => requested.Count == 0 || requested.Contains(card.Id)).ToArray();
        if (requested.Count != 0 && definitions.Length != requested.Count) throw new ArgumentException("Unknown card ID");
        var variants = args.FirstOrDefault() == "combos" ? new[] { "combo" } : new[] { "normal", "empty", "combo", "capacity" };
        string runPath = Path.Combine(AuditScenario.Output, runId);
        if (Directory.Exists(runPath)) throw new IOException("Audit run ID already exists");
        Directory.CreateDirectory(runPath);
        double speed = Engine.TimeScale;
        Engine.TimeScale = 8;
        try
        {
            foreach (var definition in definitions)
            foreach (bool upgraded in new[] { false, true })
            foreach (string variant in variants)
            {
                var scenario = new AuditScenario(player, definition, upgraded, variant);
                try
                {
                    await scenario.Prepare();
                    await scenario.CheckDisplayAndRejections();
                    await scenario.Execute();
                    scenario.CheckResult();
                    await scenario.CheckAdditional();
                }
                catch (Exception error) { scenario.Error(error); }
                scenario.Save("result", runId);
            }
        }
        finally { Engine.TimeScale = speed; }
        string marker = Path.Combine(runPath, "completed.json");
        File.WriteAllText(marker + ".tmp", JsonSerializer.Serialize(new
        {
            revision = CardCatalog.Revision, runId, completed = true,
            cards = definitions.Select(card => card.Id).ToArray(), variants
        }));
        File.Move(marker + ".tmp", marker);
    }
}

internal sealed partial class AuditScenario(Player player, CardDefinition definition, bool upgraded, string variant)
{
    internal static string Output => Path.Combine(Path.GetFullPath(
        System.Environment.GetEnvironmentVariable("JUNNA_CARD_AUDIT_OUTPUT") ?? "../../../out/tmp/full-card-tests"), "results");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private readonly ThrowingPlayerChoiceContext _context = new();
    private readonly List<object> _checks = [];
    private readonly List<CardModel> _helpers = [];
    private Creature[] _enemies = [];
    private CardModel[] _choiceCandidates = [];
    private CardModel[] _handBefore = [];
    private CardModel _source = null!;
    private CardModel? _selected;
    private CardModel? _arrow;
    private CardModel? _selfArrow;
    private int[] _beforeHp = [];
    private int _beforeEnergy;
    private int _beforeHand;
    private int _beforeDraw;
    private CardModel[] _drawOrder = [];
    private int _beforeDeck;
    private int _beforeDepletedDesires;
    private int _categoryCount;
    private bool _recording;
    private string Id => definition.Id;
    private string Text => upgraded ? definition.UpgradedText : definition.Text;
    private bool IsQuest => definition.CardType == CardType.Quest;
    private bool Empty => variant == "empty";
    private bool Enhanced => variant == "combo";
    private sealed class Selector(CardModel? preferred = null) : ICardSelector
    {
        internal string? Choice;
        internal CardModel? Preferred;
        internal int Limit = int.MaxValue;
        internal readonly List<(int Minimum, int Maximum)> PickRequests = [];
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options, int minimum, int maximum)
        {
            PickRequests.Add((minimum, maximum));
            return Task.FromResult(options.OrderBy(card => card == preferred || card == Preferred || card.Id.Entry == Choice ? 0 : 1)
                .Take(Math.Clamp(Limit, minimum, maximum)));
        }
        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> options, IReadOnlyList<CardRewardAlternative> alternatives)
            => throw new NotSupportedException();
    }
    internal void Check(string name, object? actual, object? expected)
        => _checks.Add(new { name, actual, expected, pass = Equals(actual, expected) });
    internal void Error(Exception error) => _checks.Add(new { name = "exception", pass = false, error = error.ToString() });
    internal void Save(string suffix, string? runId = null)
    {
        string directory = runId == null ? Output : Path.Combine(Output, runId);
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, $"{Id}-{(upgraded ? "upgrade" : "base")}-{variant}-{suffix}.json"),
            JsonSerializer.Serialize(new { id = Id, definition.Name, upgraded, variant,
                revision = CardCatalog.Revision, runId, checks = _checks }, Json));
    }
    internal void WriteReadiness()
    {
        var deployed = ArrowCombat.Deployed.Select(arrow => new
        {
            id = CardCatalog.DesignId(arrow.Card),
            arrow.Remaining,
            resolving = Traverse.Create(arrow).Field<bool>("Resolving").Value
        }).ToArray();
        var status = new
        {
            id = Id,
            updated = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            playPileCount = player.PlayerCombatState?.PlayPile.Cards.Count ?? 0,
            resolving = deployed.Any(arrow => arrow.resolving),
            deployed
        };
        try
        {
            Directory.CreateDirectory(Output);
            string temporary = Path.Combine(Output, "readiness.tmp");
            File.WriteAllText(temporary, JsonSerializer.Serialize(status));
            File.Move(temporary, Path.Combine(Output, "readiness.json"), overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }
    private async Task<CardModel> Add(string id, PileType pile = PileType.Hand, bool upgrade = false)
    {
        using var single = KnowledgeCombat.SingleCard();
        var card = CardCatalog.Create(id, player);
        if (upgrade && card.IsUpgradable) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
        await CardPileCmd.Add(card, pile, pile == PileType.Draw ? CardPilePosition.Bottom : CardPilePosition.Top, skipVisuals: !_recording);
        if (_recording && pile == PileType.Hand && id != Id) card.AddKeyword(CardKeyword.Retain);
        return card;
    }
    private Task<bool> Play(CardModel card) => TestGameApi.PaidPlay(_context, card, _enemies[0]);
    private async Task Finish(CardModel card)
    {
        if (ArrowCombat.Find(card) is { } arrow) await ArrowCombat.Accelerate(_context, arrow, 1000);
    }
    internal async Task Prepare(bool recording = false)
    {
        _recording = recording;
        await ModelDb.GetById<JunnaCombatHooks>(ModelDb.GetId<JunnaCombatHooks>()).BeforeCombatStart();
        foreach (var power in player.Creature.Powers.ToArray()) await PowerCmd.Remove(power);
        foreach (var card in CardActions.All(player).Concat(player.PlayerCombatState!.PlayPile.Cards).Distinct().ToArray())
        { ArrowCombat.Cancel(card); await CardPileCmd.RemoveFromCombat(card, skipVisuals: !recording); }
        _enemies = player.Creature.CombatState!.HittableEnemies.Where(enemy => enemy.IsAlive).ToArray();
        foreach (var enemy in _enemies)
        {
            foreach (var power in enemy.Powers.ToArray()) await PowerCmd.Remove(power);
            await CreatureCmd.SetMaxHp(enemy, recording ? 1000 : 1000000);
            await CreatureCmd.SetCurrentHp(enemy, recording ? 1000 : 1000000);
            await TestGameApi.LoseBlock(_context, enemy, enemy.Block, null);
        }
        await CreatureCmd.SetMaxHp(player.Creature, recording ? 200 : 100000);
        await CreatureCmd.SetCurrentHp(player.Creature, recording ? 200 : 100000);
        await TestGameApi.LoseBlock(_context, player.Creature, player.Creature.Block, null);
        player.PlayerCombatState!.Energy = 20;
        player.PlayerCombatState.IncrementTurnNumber();
        if (!Empty)
        {
            if (Id is "JG03" or "JG27" or "JT02" or "JA84" or "JA87" or "JA88" or "JK84" or "JG37" or "JK200B" or "JG36" or "JA75" or "JK131" or "JH19")
            { _selected = await Add("JB01"); _helpers.Add(_selected); }
            if (Id == "JK84")
                for (int i = 0; i < 5; i++) _helpers.Add(await Add(i % 2 == 0 ? "JB02" : "JB01"));
            if (Id is "JK11" or "JK11B") _selected = await Add(Id == "JK11" ? "JK11B" : "JK11", PileType.Exhaust);
            if (Id is "JK32" or "JK32B" or "JK32C")
                foreach (string id in new[] { "JK32", "JK32B", "JK32C" }.Where(id => id != Id)) _helpers.Add(await Add(id));
            if (Id is "JA43" or "JA71" or "JX01" or "JH22" or "JA176" or "JA177" or "JA104" or "JA119" or "JA105" or "JA35" or "JA96" or "JK67" or "JK37B" or "JK84B" or "JK362")
            {
                _arrow = await Add("JB03");
                await TestGameApi.PaidPlay(_context, _arrow, Id == "JK37B" ? _enemies[^1] : _enemies[0]);
            }
            if (Id == "JA145")
            {
                await TestGameApi.PaidPlay(_context, await Add("JK37"), _enemies[0]);
                await TestGameApi.PaidPlay(_context, await Add("JK37"), _enemies[^1]);
            }
            if (Id == "JK84B")
            {
                _selfArrow = await Add("JA15");
                await TestGameApi.PaidPlay(_context, _selfArrow);
                _helpers.Add(_selfArrow);
            }
            if (Id is "U_CARD_030" or "U_CARD_051" or "U_CARD_063" or "U_CARD_079")
            {
                _arrow = await Add("JB03");
                await Play(_arrow);
                if (Id == "U_CARD_063")
                {
                    var selfArrow = await Add("JA15");
                    await TestGameApi.PaidPlay(_context, selfArrow);
                    _helpers.Add(selfArrow);
                }
                if (Id is "U_CARD_030" or "U_CARD_079")
                {
                    var otherArrow = await Add("JB03");
                    await TestGameApi.PaidPlay(_context, otherArrow, _enemies[^1]);
                    _helpers.Add(otherArrow);
                }
            }
            if (Id is "U_CARD_130" or "U_CARD_131")
            {
                await TestGameApi.PaidPlay(_context, await Add("JB03"), _enemies[0]);
                await TestGameApi.PaidPlay(_context, await Add("JB03"), _enemies[0]);
                var groupArrow = await Add("JA76");
                await HandArrow.Play(_context, groupArrow);
                Check("群体转换飞矢默认等待", ArrowCombat.Find(groupArrow)?.Remaining, 3);
                if (_enemies.Length > 1 && (Id == "U_CARD_130" || variant == "capacity"))
                    await TestGameApi.PaidPlay(_context, await Add("JB03"), _enemies[1]);
            }
            if (definition.Knowledge)
            {
                var group = KnowledgeCombat.Group(CardCatalog.Create(Id, player));
                if (group != null)
                    foreach (string related in group.GrantedCardIds.Take(4)) _helpers.Add(await Add(related, PileType.Draw));
            }
            foreach (string id in new[] { "JB01", "JA38", "JK11", "JK133", "JB02", "JA15" })
                _helpers.Add(await Add(id, PileType.Draw));
            if (Id == "JA53") _helpers.Add(await Add("JA82", PileType.Draw));
            if (Id == "U_CARD_034")
                for (int i = 0; i < 6; i++) _helpers.Add(await Add("JB01", PileType.Draw));
            if (Id == "U_CARD_010")
                for (int i = 0; i < 3; i++) foreach (string id in new[] { "JK11", "JA38", "JF13" }) _helpers.Add(await Add(id, PileType.Draw));
        }
        _source = await Add(Id, upgrade: upgraded);
        if (Id == "U_CARD_017" && !Empty)
        {
            foreach (string helper in new[] { "JK49B", "JA38", "JF13" }) _helpers.Add(await Add(helper));
            _categoryCount = 3;
        }
        if (Id == "JK126" && !Empty)
        {
            var linked = new[] { _source, await Add("JB01", PileType.Draw), await Add("JA38", PileType.Draw) };
            AccessTools.Method(typeof(DynamicKnowledge), "Merge").Invoke(null, [player, linked]);
        }
        if (variant == "capacity")
            while (player.PlayerCombatState.Hand.Cards.Count < CardPile.MaxCardsInHand) await Add("JB02");
        if (Id == "JA81B") ((CatalogCard)_source).SetGeneratedDamage(13);
        if (Enhanced && definition.DamageCapable && definition.Type != "能力" && Id != "JA82")
            await CreatureCmd.GainBlock(_enemies[0], 7, ValueProp.Unpowered, null);
        if (Id == "U_CARD_278")
        {
            if (Empty) await Add("JB02", PileType.Draw, upgrade: true);
            _drawOrder = player.PlayerCombatState.DrawPile.Cards.ToArray();
            if (recording) await Add("JA71");
        }
        if (definition.CostsX) player.PlayerCombatState.Energy = Empty ? 0 : 3;
        if (Id == "JA67") player.PlayerCombatState.Energy = upgraded ? definition.UpgradedCost : definition.Cost;
        if (recording && (CardCatalog.IsArrow(_source) || _arrow != null || definition.Type == "能力"
            || Id is "JT02" or "JA84" or "JA88" or "JK84" or "JG37" or "JA108" or "U_CARD_023") && Id != "JA71")
        {
            var complete = await Add("JA71");
            complete.AddKeyword(CardKeyword.Retain);
        }
        if (recording && Id == "JK254")
        {
            await Add("JK11B");
            await Add("JK11");
        }
        if (recording && Id == "JK27")
        {
            await Add("JK11B");
            await Add("JK11", PileType.Draw);
        }
        if (recording && Id == "U_CARD_208") await Add("JB03");
        if (recording && Id == "U_CARD_207")
        {
            await Add("JB02");
            await Add("JA53");
            await Add("U_CARD_033");
        }
        if (recording && Id == "U_CARD_206")
            for (int i = 0; i < 3; i++) CostChanges.SetFixed(await Add("JK49B"), 0);
        if (recording && Id == "U_CARD_214")
        {
            var permanent = player.RunState.CreateCard(CardCatalog.Model(Id), player);
            if (upgraded) { permanent.UpgradeInternal(); permanent.FinalizeUpgradeInternal(); }
            await CardPileCmd.Add(permanent, PileType.Deck, skipVisuals: true);
            _source.DeckVersion = permanent;
            Shine.SetState(permanent, 1, 1);
            Shine.SetState(_source, 1, 1);
        }
        if (recording && Id == "JA105") await Add("JB03");
        if (recording && Id == "U_CARD_187")
        {
            var existingMeteor = (CatalogCard)await Add("JA81B");
            existingMeteor.SetGeneratedDamage(8);
            await Play(existingMeteor);
            await Add("JA71");
        }
        if (recording && Id is "JA22" or "JA118" or "JA205" or "U_CARD_012") await Add("JA38");
        if (recording && Id is "JK37C" or "U_CARD_181")
        {
            CostChanges.SetFixed(await Add("JB01"), 0);
            CostChanges.SetFixed(await Add("JB01", upgrade: true), 0);
        }
        if (recording && Id == "JZ05") await Add("JB01");
        if (recording && Id is "JK235" or "JK260") await Add("JK49B");
        if (recording && Id == "U_CARD_016")
            foreach (string id in new[] { "JK49B", "JA38", "JF13" }) await Add(id);
        if (recording && Id == "U_CARD_013") await Play(await Add("JB03"));
        if (recording && Id == "U_CARD_052" && _enemies.Length > 1)
            await CreatureCmd.SetCurrentHp(_enemies[0], 1);
        if (recording && Id == "U_CARD_034")
        {
            for (int i = 0; i < 7; i++) await Add("JB02");
            for (int i = 0; i < 10; i++) await Add("JB01", PileType.Draw);
        }
        if (recording && Id == "U_CARD_033") await Add("JB01");
        if (recording && Id == "U_CARD_047") await Add("JB01");
        if (recording && Id == "U_CARD_179")
        {
            using var single = KnowledgeCombat.SingleCard();
            var permanent = player.RunState.CreateCard(CardCatalog.Model(Id), player);
            await CardPileCmd.Add(permanent, PileType.Deck, skipVisuals: true);
            await CardPileCmd.Add(player.RunState.CreateCard(CardCatalog.Model("JK49B"), player), PileType.Deck, skipVisuals: true);
            _source.DeckVersion = permanent;
            Shine.SetState(permanent, 1, 6);
            Shine.SetState(_source, 1, 6);
            foreach (var enemy in _enemies.Skip(1)) await CreatureCmd.Kill(enemy);
            await CreatureCmd.SetCurrentHp(_enemies[0], 1);
        }
        if (recording && Id == "JK314")
        {
            using var single = KnowledgeCombat.SingleCard();
            var main = player.RunState.CreateCard(CardCatalog.Model(Id), player);
            var desires = Enumerable.Range(0, 3).Select(_ => player.RunState.CreateCard(CardCatalog.Model("JK122B"), player)).ToArray();
            var group = desires.Prepend(main).ToArray();
            foreach (var member in group) await CardPileCmd.Add(member, PileType.Deck, skipVisuals: true);
            _source.DeckVersion = main;
            foreach (var permanent in desires)
            {
                Shine.SetState(permanent, 1, 3);
                var desire = player.Creature.CombatState!.CloneCard(permanent);
                desire.DeckVersion = permanent;
                await CardPileCmd.Add(desire, PileType.Hand);
            }
        }
        if (recording && Id is "U_CARD_008" or "JK127" or "JS19")
        {
            foreach (var enemy in _enemies)
            { await CreatureCmd.SetMaxHp(enemy, 6); await CreatureCmd.SetCurrentHp(enemy, 6); }
            await Add("JK275");
            using var single = KnowledgeCombat.SingleCard();
            var knowledge = player.RunState.CreateCard(CardCatalog.Model("JK49B"), player);
            await CardPileCmd.Add(knowledge, PileType.Deck, skipVisuals: true);
            if (Id == "JS19")
            {
                var permanent = player.RunState.CreateCard(CardCatalog.Model(Id), player);
                await CardPileCmd.Add(permanent, PileType.Deck, skipVisuals: true);
                _source.DeckVersion = permanent;
                Shine.SetState(permanent, 1, 9);
                Shine.SetState(_source, 1, 9);
            }
        }
        _beforeHp = _enemies.Select(enemy => enemy.CurrentHp).ToArray();
        _beforeEnergy = player.PlayerCombatState.Energy;
        _beforeHand = player.PlayerCombatState.Hand.Cards.Count;
        _beforeDraw = player.PlayerCombatState.DrawPile.Cards.Count;
        _beforeDeck = player.Deck.Cards.Count;
        if (Id is "JK84" or "U_CARD_023")
            _choiceCandidates = player.PlayerCombatState.Hand.Cards.Where(card => card != _source).ToArray();
        if (Id == "JK206B")
        {
            _choiceCandidates = player.PlayerCombatState.DrawPile.Cards.Where(CardCatalog.IsKnowledge).ToArray();
            _handBefore = player.PlayerCombatState.Hand.Cards.ToArray();
        }
        _beforeDepletedDesires = Shine.GetDepletedCards(player).Count(entry => entry.ModelId == CardCatalog.Model("JK122B").Id.ToString());
        Save("prepared");
        if (recording) WriteReadiness();
    }
    internal async Task CheckDisplayAndRejections()
    {
        Check("名称", _source.Title, definition.Name + (upgraded && !IsQuest ? Id == "JK82" ? "+1" : "+" : ""));
        Check("类型", _source.Type, definition.CardType);
        Check("稀有度", _source.Rarity, definition.CardRarity);
        Check("费用", _source.EnergyCost.GetWithModifiers(CostModifiers.None), upgraded ? definition.UpgradedCost : definition.Cost);
        Check("X费用", _source.EnergyCost.CostsX, definition.CostsX);
        Check("知识关键词", CardCatalog.IsKnowledge(_source), definition.Knowledge);
        if (Id == "JK314")
            _source.UpdateDynamicVarPreview(CardPreviewMode.Normal, _enemies[0], _source.DynamicVars);
        string description = _source.GetDescriptionForPile(PileType.Hand);
        if (Id == "U_CARD_210")
        {
            const string dimmed = "[color=#9e9e9e]获得此牌时，随机移除牌组中的一张防御。[/color]";
            Check("战斗手牌取得效果整句置灰", description.Contains(dimmed), true);
            Check("战斗内牌组预览同样置灰",
                CardCatalog.Model(Id).GetDescriptionForPile(PileType.Deck).Contains(dimmed), true);
            Check("格挡文字保持其高亮", description.Contains("[gold]格挡[/gold]"), true);

            var outOfBattle = CardCatalog.Model(Id).Description;
            outOfBattle.Add("InBattle", false);
            CardCatalog.Model(Id).DynamicVars.AddTo(outOfBattle);
            var outsideText = outOfBattle.GetFormattedText();
            Check("战斗外的取得效果保留防御高亮",
                outsideText.Contains("获得此牌时，随机移除牌组中的一张[gold]防御[/gold]。"), true);
        }
        if (Id == "U_CARD_017")
        {
            int damage = upgraded ? 10 : 7;
            string rendered = Regex.Replace(description, @"\[[^\]]+\]", "");
            Check("卡面显示当前单次伤害", rendered.Contains($"造成{damage}点伤害"), true);
            Check("牌库隐藏手牌抽牌备注",
                CardCatalog.Model(Id).GetDescriptionForPile(PileType.None).Contains("（抽"), false);
        }
        if (Id == "JK314")
        {
            string rendered = Regex.Replace(description, @"\[[^\]]+\]", "");
            Check("卡面显示当前攻击段数", rendered.Contains($"共{1 + _beforeDepletedDesires}段"), true);
        }
        if (Id == "U_CARD_278")
        {
            string rendered = Regex.Replace(description, @"\[[^\]]+\]", "");
            string x = upgraded ? "X+1" : "X";
            Check("手牌保留X费选牌表达式", rendered.Contains($"抽牌堆{x}张牌"), true);
        }
        Check("本地化完整", !description.Contains("ERROR") && !description.Contains('{') && !description.Contains('}'), true);
        Check("卡图资源", ResourceLoader.Exists(((JunnaCard)_source).CustomPortraitPath), true);
        if (Id == "JA108")
        {
            int count = player.PlayerCombatState!.DrawPile.Cards.Count(CardCatalog.IsArrow);
            Check("战斗内动态飞矢张数", description.Contains($"（共{count}张）"), true);
            Check("战斗外隐藏动态备注", CardCatalog.Model(Id).GetDescriptionForPile(PileType.Deck).Contains("（共"), false);
            if (Enhanced)
            {
                var added = await Add("JB03", PileType.Draw);
                Check("飞矢入堆后更新备注", _source.GetDescriptionForPile(PileType.Hand).Contains($"（共{count + 1}张）"), true);
                await CardPileCmd.Add(added, PileType.Discard, skipVisuals: true);
                Check("飞矢离开抽牌堆更新备注", _source.GetDescriptionForPile(PileType.Hand).Contains($"（共{count}张）"), true);
            }
        }
        foreach (var value in definition.Values)
        {
            if (!_source.DynamicVars.ContainsKey(value.Name)) continue;
            Check("动态数值 " + value.Name, _source.DynamicVars[value.Name].BaseValue,
                Id == "JA81B" && value.Name == "Damage" ? 13m : (decimal)(_source.IsUpgraded ? value.Upgraded : value.Base));
        }
        if (!definition.CostsX && CardActions.Cost(_source) > 0)
        {
            player.PlayerCombatState!.Energy = CardActions.Cost(_source) - 1;
            Check("能量不足拒绝打出", await Play(_source), false);
            Check("拒绝后保留手牌", _source.Pile?.Type, PileType.Hand);
            Check("拒绝后没有伤害", _enemies[0].CurrentHp, _beforeHp[0]);
            player.PlayerCombatState.Energy = _beforeEnergy;
        }
        if (IsQuest)
        {
            Check("任务具有不可打出且不可升级", _source.Keywords.Contains(CardKeyword.Unplayable) &&
                !_source.IsUpgradable && _source.MaxUpgradeLevel == 0, true);
            return;
        }
        _source.AddKeyword(CardKeyword.Unplayable);
        Check("不可打出拒绝结算", await Play(_source), false);
        Check("拒绝后能量", player.PlayerCombatState!.Energy, _beforeEnergy);
        _source.RemoveKeyword(CardKeyword.Unplayable);
    }
    internal async Task Execute()
    {
        using var selector = TestGameApi.UseSelector(new Selector(_selected));
        AuditObserver.Drawn.Clear();
        AuditObserver.StarburstEnergyAtDamage = null;
        if (IsQuest || Id == "U_CARD_225")
        {
            Check(IsQuest ? "任务不能打出" : "无队友时拒绝选择敌人", await Play(_source), false);
            Check("拒绝打出后费用及牌区不变", player.PlayerCombatState!.Energy == _beforeEnergy &&
                _source.Pile?.Type == PileType.Hand, true);
            return;
        }
        Check("支付并打出", await Play(_source), true);
        if (ArrowCombat.Find(_source) is { } arrow)
        {
            int turns = definition.Values.Single(value => value.Name == "Turns") is { } number
                ? upgraded ? number.Upgraded : number.Base : 0;
            Check("布置初始计数", arrow.Remaining, turns);
            Check("布置阶段等待伤害", _enemies[0].CurrentHp, _beforeHp[0]);
            if (_arrow == null && arrow.Remaining > 1)
            {
                player.PlayerCombatState!.IncrementTurnNumber();
                var hooks = ModelDb.GetById<JunnaCombatHooks>(ModelDb.GetId<JunnaCombatHooks>());
                await hooks.AfterPlayerTurnStartLate(_context, player);
                int remaining = arrow.Remaining;
                Check("自然倒计时一步", remaining, turns - 1);
                await hooks.AfterPlayerTurnStartLate(_context, player);
                Check("同回合倒计时去重", arrow.Remaining, remaining);
            }
            await Finish(_source);
        }
    }
    internal void CheckResult()
    {
        if (IsQuest || Id == "U_CARD_225")
        {
            Check("拒绝打出保留原牌组及敌人生命", player.Deck.Cards.Count == _beforeDeck &&
                _enemies.Select(enemy => enemy.CurrentHp).SequenceEqual(_beforeHp), true);
            return;
        }
        var match = Regex.Match(Text, @"(?:造成|敌人造成)(\d+)点伤害(?:([0-9]+)次)?");
        int damage = match.Success ? int.Parse(match.Groups[1].Value) : 0;
        int hits = match.Groups[2].Success ? int.Parse(match.Groups[2].Value) : 1;
        if (Id == "JK314") hits += _beforeDepletedDesires;
        if (Id == "JA81B") damage = 13;
        if (Id == "JK37") damage = upgraded ? 60 : 50;
        if (Id == "JK48") damage += player.Deck.Cards.Count(CardCatalog.IsKnowledge);
        if (Id == "U_CARD_228") damage = _beforeDeck + (upgraded ? 10 : 0);
        if (Id == "JK206") damage = _beforeDeck + (upgraded ? 8 : 0);
        if (Id is "JA82" or "U_CARD_030" or "U_CARD_186" or "U_CARD_187") damage = 0;
        if (!Empty && Id == "U_CARD_051") damage *= 2;
        if (definition.Type == "能力") damage = 0;
        int expected = damage * hits;
        if (Id != "JZ05")
        {
            for (int i = 0; i < _enemies.Length; i++)
            {
                int supportDamage = !Empty && Id is "JA71" ? 25 : 0;
                bool group = _source.TargetType == TargetType.AllEnemies;
                int shield = i == 0 && Enhanced && definition.DamageCapable && definition.Type != "能力" && Id != "JA82" ? 7 : 0;
                int targetDamage = i == 0 || group ? expected : 0;
                if (!Empty && Id == "U_CARD_130" && i == 0)
                    targetDamage += (_enemies.Length > 1 ? 4 : 3) * (upgraded ? 6 : 4);
                if (!Empty && Id == "U_CARD_131" && (i == 0 || i == 1 && variant == "capacity"))
                    targetDamage += damage;
                Check("目标" + i + "伤害", _beforeHp[i] - _enemies[i].CurrentHp, Math.Max(0, targetDamage - shield) + (i == 0 ? supportDamage : 0));
            }
        }
        var blockMatch = Regex.Match(Text, @"获得(\d+)点格挡");
        int block = blockMatch.Success ? int.Parse(blockMatch.Groups[1].Value) : 0;
        if (definition.Type == "能力") block = 0;
        if (Id == "JK48B") block += player.Deck.Cards.Count(CardCatalog.IsKnowledge);
        if (_recording && CardCatalog.IsArrow(_source)) block += 12;
        Check("格挡", player.Creature.Block, block);
        if (Id == "U_CARD_047")
            Check("力量层数", player.Creature.GetPower<StrengthPower>()?.Amount, upgraded ? 10 : 8);
        else if (definition.Type == "能力")
            CheckInstalledPower("能力安装");
        else if (Id is "U_CARD_214" or "U_CARD_288")
            Check("闪耀1结算后离开战斗", _source.Pile == null, true);
        else if (Id == "U_CARD_227")
            Check("协防后重新布置原版飞矢", ArrowCombat.Find(_source) is { Remaining: 1 }, true);
        else if (Id == "U_CARD_241B")
        {
            var replacement = CardActions.Named(player, "U_CARD_241").SingleOrDefault();
            Check("完成后转换为翠色之光", _source.Pile == null && replacement != null, true);
            Check("转换保留版本", replacement?.IsUpgraded, upgraded);
            Check("翠色之光回到手牌", replacement?.Pile?.Type, PileType.Hand);
        }
        else if (Id is not ("JA67" or "U_CARD_031"))
            Check("结算后去向", _source.Pile?.Type ?? PileType.None,
                (upgraded ? definition.UpgradedExhaust : definition.Exhaust) ? PileType.Exhaust : PileType.Discard);
        if (Id == "U_CARD_260") Check("重铸结算后耗能为2", CardActions.Cost(_source), 2);
        if (Id == "U_CARD_278")
        {
            var deployed = ArrowCombat.Deployed.Where(arrow => _drawOrder.Contains(arrow.Card)).ToArray();
            int expectedSelections = Math.Min(_beforeEnergy + (upgraded ? 1 : 0), _drawOrder.Length);
            Check("按X和版本布置实选原牌", deployed.Length, expectedSelections);
            Check("所有实选牌按3回合布置", deployed.All(arrow => arrow.Remaining == 3), true);
            Check("未选牌原序不变", player.PlayerCombatState!.DrawPile.Cards.SequenceEqual(
                _drawOrder.Except(deployed.Select(arrow => arrow.Card))), true);
            Check("仅支付源牌X费", player.PlayerCombatState.Energy, 0);
        }
        Check("结算不永久增牌", player.Deck.Cards.Count, _beforeDeck);
        if (Id is "JA81" or "JA76" or "JA82" or "U_CARD_030" or "U_CARD_186" or "U_CARD_187")
        {
            var generated = ArrowCombat.Deployed.Where(arrow => CardCatalog.DesignId(arrow.Card) == "JA81B").ToArray();
            int count = Id switch
            {
                "JA82" => _beforeEnergy,
                "JA76" => _enemies.Length,
                "U_CARD_030" => Empty ? 0 : 2,
                "U_CARD_186" => upgraded ? 4 : 3,
                _ => 1,
            };
            Check("流星数量", generated.Length, count);
            Check("流星版本", generated.All(arrow => !arrow.Card.IsUpgraded && arrow.Remaining == 2), true);
            if (Id == "U_CARD_030")
                Check("倾泻的星光逐张记录流星伤害", generated.All(arrow => arrow.Card.DynamicVars.Damage.BaseValue == (upgraded ? 20 : 16)), true);
            if (Id is "JA81" or "JA76")
                Check("流星记录攻击结算的总伤害和对应敌人", generated.All(arrow =>
                    arrow.Card.DynamicVars.Damage.BaseValue == damage &&
                    (Id == "JA76" ? _enemies.Contains(arrow.Target) : arrow.Target == _enemies[0])), true);
            if (Id == "JA76")
                Check("横扫对每个受击敌人各布置一支", generated.Select(arrow => arrow.Target).Distinct().Count(), _enemies.Length);
            if (Id == "JA82")
                Check("流星之矢按版本设定流星伤害", generated.All(arrow => arrow.Card.DynamicVars.Damage.BaseValue == (upgraded ? 26 : 20)), true);
            if (Id == "U_CARD_186")
                Check("无数星辰逐张布置八点伤害的基础流星", generated.All(arrow => arrow.Card.DynamicVars.Damage.BaseValue == 8), true);
            if (Id == "U_CARD_187")
                Check("新布置的十六伤害流星获得伶俐", generated.All(arrow => arrow.Card.DynamicVars.Damage.BaseValue == 16 &&
                    arrow.Card.Enchantment is MegaCrit.Sts2.Core.Models.Enchantments.Adroit enchantment &&
                    enchantment.Amount == (upgraded ? 6 : 4)), true);
        }
        if (Id is "JK272" or "JK272B" or "JA58")
            foreach (var enemy in _enemies)
            {
                if (Id != "JK272B") Check("虚弱层数", enemy.GetPower<WeakPower>()?.Amount, Id == "JA58" && upgraded ? 3 : 2);
                if (Id != "JK272") Check("易伤层数", enemy.GetPower<VulnerablePower>()?.Amount, Id == "JA58" && upgraded ? 3 : 2);
            }
        if (_selected != null)
        {
            if (Id == "JT02") { Check("改编后飞矢", CardCatalog.IsArrow(_selected), true); Check("改编后费用", CardActions.Cost(_selected), 0); }
            if (Id is "JK11" or "JK11B") Check("关联牌移入手牌或原生满手牌去向", _selected.Pile?.Type,
                variant == "capacity" ? PileType.Discard : PileType.Hand);
        }
        if (Id == "JA176") Check("布置复制数量", ArrowCombat.Deployed.Count, Empty ? 0 : 2);
        if (Id is "JK32" or "JK32B" or "JK32C")
            foreach (var partner in _helpers.Where(card => card.Pile?.Type == PileType.Hand))
                Check("三联牌费用归零 " + CardCatalog.DesignId(partner), CardActions.Cost(partner), 0);
        if (Id is "JA84" or "JA88" or "JG37")
        {
            if (_selected != null) Check("手牌作为三回合飞矢", ArrowCombat.Find(_selected)?.Remaining, 3);
        }
        if (Id == "JK84")
        {
            var arrows = ArrowCombat.Deployed.ToArray();
            Check("相信我们布置数量上限", arrows.Length, Math.Min(2, _choiceCandidates.Length));
            Check("相信我们保留材料原件及完整倒计时",
                arrows.All(arrow => _choiceCandidates.Contains(arrow.Card) && arrow.Remaining == 3), true);
            Check("相信我们未选择材料仍在手牌", _choiceCandidates
                .Where(card => arrows.All(arrow => arrow.Card != card)).All(card => card.Pile?.Type == PileType.Hand), true);
        }
        if (Id == "JA65")
            Check("抽牌堆飞矢免费打出", ArrowCombat.Deployed.Count, Empty ? 0 : 1);
        if (Id is "JA67" or "U_CARD_031")
        {
            var turns = definition.Values.Single(value => value.Name == "Turns");
            Check("同一个原牌重打并重新布置倒计时", ArrowCombat.Find(_source)?.Remaining, upgraded ? turns.Upgraded : turns.Base);
        }
        if (Id == "U_CARD_036")
            foreach (var enemy in _enemies)
            {
                int stacks = enemy == _enemies[0] ? 9 : 0;
                Check("拔去獠牙易伤仅作用于指定目标", enemy.GetPower<VulnerablePower>()?.Amount ?? 0, stacks);
                Check("拔去獠牙虚弱仅作用于指定目标", enemy.GetPower<WeakPower>()?.Amount ?? 0, stacks);
            }
        if (Id == "U_CARD_052")
            Check("敌人存活时最后一刺只支付原费用", player.PlayerCombatState!.Energy - _beforeEnergy, -1);
        if (Id == "U_CARD_063" && _arrow != null)
        {
            Check("对敌箭倒计时不变", ArrowCombat.Find(_arrow)?.Remaining, 3);
            var ownArrow = _helpers.First(card => CardCatalog.DesignId(card) == "JA15");
            Check("自用箭加速至零即完成", ArrowCombat.Find(ownArrow), null);
            Check("完成的自用箭正常弃置", ownArrow.Pile?.Type, PileType.Discard);
        }
        if (Id == "U_CARD_079" && _arrow != null)
        {
            Check("攻击目标所对应飞矢加速一回合", ArrowCombat.Find(_arrow)?.Remaining, 2);
            var other = _helpers.First();
            Check("其他目标飞矢倒计时不变", ArrowCombat.Find(other)?.Remaining, 3);
        }
        if (Id == "JA17") Check("下回合能量登记", player.Creature.GetPower<EnergyNextTurnPower>()?.Amount, 2);
        if (Id == "JK37B" && _arrow != null) Check("命中注定转移已有飞矢目标", ArrowCombat.Find(_arrow)?.Target == _enemies[0], true);
        if (Id == "JK84B" && _arrow != null)
        {
            Check("敌方目标飞矢加速一次", ArrowCombat.Find(_arrow)?.Remaining, 2);
            Check("自己的目标飞矢保持倒计时",
                ArrowCombat.Find(_selfArrow!)?.Remaining, HandArrow.Turns(_selfArrow!));
        }
        if (Id == "JH24") Check("最大能量增加", player.PlayerCombatState!.MaxEnergy, 4);
        if (Id == "JA105" && _arrow != null)
        {
            Check("安装时已有飞矢保持三回合", ArrowCombat.Find(_arrow)?.Remaining, 3);
            Check("安装时已有飞矢保留关键词", _arrow.Keywords.Contains(CardKeyword.Exhaust), false);
        }
        if (Id == "U_CARD_005")
        {
            var children = ArrowCombat.Deployed.ToArray();
            Check("星屑衍生布置", children.Length, 2);
            Check("星屑的两个独立复制保留源牌升级状态", children.Select(arrow => arrow.Card).Distinct().Count() == 2 &&
                children.All(arrow => arrow.Card != _source && CardCatalog.DesignId(arrow.Card) == Id && arrow.Card.IsUpgraded == upgraded), true);
            Check("星屑复制沿用目标及完整倒计时", children.All(arrow => arrow.Target == _enemies[0] && arrow.Remaining == 3), true);
            Check("仅源牌支付2费", player.PlayerCombatState!.Energy, _beforeEnergy - 2);
        }
        if (Id is "JA43" or "JA177")
        {
            if (_arrow != null) Check("原飞矢加速", ArrowCombat.Find(_arrow)?.Remaining, 2);
        }
        if (Id == "U_CARD_017")
            Check("每个在手类别抽一张牌", AuditObserver.Drawn.Count,
                Math.Min(_categoryCount, CardPile.MaxCardsInHand - _beforeHand + 1));
        if (Id == "U_CARD_009") Check("三类别最大配对数量", player.PlayerCombatState!.Hand.Cards.Count - (_beforeHand - 1), Empty ? 0 : Math.Min(3, CardPile.MaxCardsInHand - _beforeHand + 1));
        if (definition.Type != "能力")
        {
            var draw = Regex.Match(Text, @"抽(\d+)张牌");
            if (Id == "JK365") draw = Match.Empty; // Its ordinary draw and linked draws are checked together below.
            if (Id == "U_CARD_034")
            {
                int requested = draw.Groups[1].ValueAsInt();
                int available = Math.Min(requested, _beforeDraw);
                int toHand = Math.Min(available, CardPile.MaxCardsInHand - _beforeHand + 1);
                Check("正常抽牌事件仅包含入手的牌", AuditObserver.Drawn.Count, toHand);
                Check("抽牌堆减少入手和溢出的总数", _beforeDraw - player.PlayerCombatState!.DrawPile.Cards.Count, available);
                Check("每张溢出的原牌成为三回合飞矢", ArrowCombat.Deployed.Count(arrow => arrow.Remaining == 3 && _helpers.Contains(arrow.Card)), available - toHand);
                draw = Match.Empty;
            }
            if (draw.Success)
                Check("普通抽牌数量", _beforeDraw - player.PlayerCombatState!.DrawPile.Cards.Count,
                    Empty ? 0 : Math.Min(int.Parse(draw.Groups[1].Value), CardPile.MaxCardsInHand - _beforeHand + 1));
            var energy = Regex.Match(Text, @"获得(\d+)点能量");
            if (energy.Success && !Text.Contains("下回合") && Id is not ("JH24" or "JK137" or "U_CARD_052"))
                Check("即时能量", player.PlayerCombatState!.Energy - _beforeEnergy,
                    int.Parse(energy.Groups[1].Value) - (upgraded ? definition.UpgradedCost : definition.Cost));
        }
        if (!_recording && Id == "U_CARD_032")
            Check("星光迸发先伤害再返还能量", AuditObserver.StarburstEnergyAtDamage, _beforeEnergy - 4);
        if (Id == "U_CARD_033")
            Check("超常发挥仅升级版获得保留", _source.Keywords.Contains(CardKeyword.Retain), upgraded);
        Check("手牌容量", player.PlayerCombatState!.Hand.Cards.Count <= CardPile.MaxCardsInHand, true);
        if (Id == "JA53")
        {
            var drawn = AuditObserver.Drawn.ToArray();
            Check("备箭抽取实际零费牌数量", drawn.Length, Empty ? 0 : Math.Min(2, CardPile.MaxCardsInHand - _beforeHand + 1));
            Check("备箭排除正费用及X费牌", drawn.All(c => CardActions.HasNumericCost(c) && CardActions.Cost(c) == 0), true);
        }
        if (Id == "JA108")
        {
            Check("抽牌堆飞矢全部离开原牌堆", player.PlayerCombatState.DrawPile.Cards.Any(CardCatalog.IsArrow), false);
            Check("抽牌堆实际飞矢布置", _helpers.Where(CardCatalog.IsArrow).All(c => ArrowCombat.Find(c) != null), true);
        }
        if (Id == "JA145")
        {
            var arrows = ArrowCombat.Deployed.ToArray();
            Check("瞄准射击保留仍在等待的两支飞矢", arrows.Length, Empty ? 0 : 2);
            Check("瞄准射击逐次推进所有候选的合计回合", arrows.Sum(arrow => arrow.Remaining),
                Empty ? 0 : 18 - (upgraded ? 3 : 2));
        }
        if (Id == "JK206B")
        {
            var received = player.PlayerCombatState!.Hand.Cards.Except(_handBefore).ToArray();
            int availableSpace = CardPile.MaxCardsInHand - _beforeHand + 1;
            Check("读些什么实际取得指定数量", received.Length,
                Math.Min(upgraded ? 2 : 1, Math.Min(availableSpace, _choiceCandidates.Length)));
            Check("读些什么只移动抽牌堆中符合条件的原件", received.All(_choiceCandidates.Contains), true);
            Check("查阅为移牌而非抽牌", AuditObserver.Drawn.Count, 0);
        }
        if (Id == "JK235B")
        {
            var received = player.PlayerCombatState.Hand.Cards.Except(_helpers.Where(c => c == _selected)).ToArray();
            if (variant != "capacity") Check("知识检索限定类别", received.All(CardCatalog.IsKnowledge), true);
        }
        if (Id == "JK126")
        {
            Check("抽取动态关联的全部同名实际牌", AuditObserver.Drawn.Count, Empty ? 0 : Math.Min(4, CardPile.MaxCardsInHand - _beforeHand + 1));
            Check("动态关联抽牌排除无关牌", AuditObserver.Drawn.All(c => CardCatalog.DesignId(c) is "JB01" or "JA38"), true);
        }
        if (Shine.GetState(_source) is { } shine)
            Check("闪耀完整结算扣一次", shine.Remaining, shine.Maximum - 1);
    }
    internal async Task CheckAdditional()
    {
        var selection = new Selector(_selected);
        using var selector = TestGameApi.UseSelector(selection);
        if (Id == "JK37C") await CheckDistantStars();
        if (Id == "U_CARD_023") await CheckDreamButton();
        if (Id == "JK84" && Enhanced)
        {
            await ClearCards();
            var source = await Add(Id, upgrade: upgraded);
            var material = await Add("JB01");
            selection.Limit = 0;
            await Play(source);
            selection.Limit = int.MaxValue;
            Check("相信我们可以零张确认", ArrowCombat.Deployed.Count, 0);
            Check("零张确认不移动材料且来源按版本进入对应牌堆", material.Pile?.Type == PileType.Hand &&
                source.Pile?.Type == (upgraded ? PileType.Discard : PileType.Exhaust), true);
        }
        if (Id == "U_CARD_005" && Enhanced)
        {
            var child = (CatalogCard)ArrowCombat.Deployed.First().Card;
            Check("星屑复制继承源牌伤害", child.Value("Damage"), upgraded ? 25 : 20);
            int modifiedDamage = (upgraded ? 25 : 20) + 3;
            child.SetGeneratedDamage(modifiedDamage);
            int before = _enemies[0].CurrentHp;
            await Finish(child);
            Check("星屑复制按修改后的伤害结算", before - _enemies[0].CurrentHp, modifiedDamage);
            Check("首张复制完成后再打出两张带当前伤害的复制",
                ArrowCombat.Deployed.Count == 3 && ArrowCombat.Deployed.Count(arrow =>
                    arrow.Card is CatalogCard card && card.IsUpgraded == upgraded && card.Value("Damage") == modifiedDamage) == 2, true);
            Check("复制自身完成后消耗", child.Pile?.Type, PileType.Exhaust);
        }
        if (definition.Type == "能力" && Id is not ("U_CARD_047" or "U_CARD_188" or "U_CARD_226" or "U_CARD_229" or "U_CARD_230"))
        {
            var power = player.Creature.Powers.OfType<CatalogPower>().First(p => p.DesignId == Id);
            if (Id is "JK32" or "JA35" or "JA144" or "JH59" or "U_CARD_010")
            {
                int hand = player.PlayerCombatState!.Hand.Cards.Count;
                int energy = player.PlayerCombatState.Energy;
                player.PlayerCombatState.IncrementTurnNumber();
                if (Id == "JA144") await power.BeforeHandDraw(player, _context, player.Creature.CombatState!);
                else await power.AfterPlayerTurnStart(_context, player);
                if (Id == "JH59") Check("北极星回合触发", player.PlayerCombatState.Energy - energy, 1);
                if (Id == "JK32") Check("掌舵回合抽牌", player.PlayerCombatState.Hand.Cards.Count - hand,
                    Empty ? 0 : Math.Min(upgraded ? 2 : 1, CardPile.MaxCardsInHand - hand));
                if (Id == "JA144") Check("稳步前进生成", player.PlayerCombatState.Hand.Cards.Count - hand, 1);
                if (Id == "JA35" && _arrow != null)
                    Check("回合开始飞矢加速", ArrowCombat.Find(_arrow)?.Remaining ?? 0,
                        Math.Max(0, 3 - Regex.Match(Text, @"加速(\d+)回合").Groups[1].ValueAsInt()));
                if (Id == "U_CARD_010")
                {
                    int expected = Empty ? 0 : Math.Min(1, CardPile.MaxCardsInHand - hand);
                    Check("首次知识检索", player.PlayerCombatState.Hand.Cards.Count - hand, expected);
                    foreach (int category in new[] { 0, 2, 1 })
                    {
                        var before = player.PlayerCombatState.Hand.Cards.ToHashSet();
                        expected = Empty ? 0 : Math.Min(1, CardPile.MaxCardsInHand - before.Count);
                        player.PlayerCombatState.IncrementTurnNumber();
                        await power.AfterPlayerTurnStart(_context, player);
                        var added = player.PlayerCombatState.Hand.Cards.Where(card => !before.Contains(card)).ToArray();
                        Check("循环类别 " + category, added.Length == expected && added.All(card => CardTutors.Matches(card, category)), true);
                    }
                }
            }
            if (Id is "JK235" or "JK260" or "JA118")
            {
                var trigger = await Add(Id == "JA118" ? "JA38" : "JK49B");
                int block = player.Creature.Block;
                int hp = _enemies.Sum(enemy => enemy.CurrentHp);
                await Play(trigger);
                if (Id == "JK235") Check("教科书知识触发", hp - _enemies.Sum(enemy => enemy.CurrentHp),
                    upgraded ? 4 : 3);
                if (Id == "JK235" && variant == "normal")
                {
                    hp = _enemies.Sum(enemy => enemy.CurrentHp);
                    await Play(await Add("JK235", upgrade: !upgraded));
                    Check("叠加时由已有教科书触发", hp - _enemies.Sum(enemy => enemy.CurrentHp), upgraded ? 4 : 3);
                    Check("教科书叠加伤害层数", power.Amount, 7);
                    Check("教科书状态显示伤害", power.DisplayAmount, 7);
                    var description = power.SmartDescription;
                    power.DynamicVars.AddTo(description);
                    var powerText = Regex.Replace(description.GetFormattedText(), @"\[[^\]]+\]", "");
                    Check("教科书叠加描述", powerText, "打出知识牌后，对随机敌人造成7点伤害。");

                    var before = _enemies.Select(enemy => enemy.CurrentHp).ToArray();
                    var history = CombatManager.Instance.History;
                    int start = history.Entries.Count();
                    await Play(await Add("JK49B"));
                    Check("教科书叠加只产生一次伤害事件",
                        history.Entries.Skip(start).OfType<DamageReceivedEntry>().Count(), 1);
                    Check("教科书叠加伤害集中在一名敌人",
                        _enemies.Select((enemy, i) => before[i] - enemy.CurrentHp).Where(loss => loss != 0).SequenceEqual([7]), true);
                }
                if (Id == "JK260") Check("每回合首次知识力量", player.Creature.GetPower<StrengthPower>()?.Amount, upgraded ? 3 : 2);
                if (Id == "JA118")
                {
                    Check("箭阵打出飞矢格挡", player.Creature.Block - block, upgraded ? 3 : 2);
                    var description = new MegaCrit.Sts2.Core.Localization.LocString("powers", "JUNNA_CATALOG.smartDescription");
                    power.DynamicVars.AddTo(description);
                    string powerText = Regex.Replace(description.GetFormattedText(), @"\[[^\]]+\]", "");
                    Check("箭阵能力说明数值", powerText.Contains($"获得{(upgraded ? 3 : 2)}点格挡"), true);
                }
            }
            if (Id == "A")
            {
                var before = player.PlayerCombatState!.DrawPile.Cards.ToArray();
                await power.BeforeSideTurnEnd(_context, MegaCrit.Sts2.Core.Combat.CombatSide.Player, [player.Creature]);
                Check("回合末心得生成数量", player.PlayerCombatState.DrawPile.Cards.Count - before.Length, 1);
                Check("随机入堆保留原牌序", player.PlayerCombatState.DrawPile.Cards.Where(before.Contains).SequenceEqual(before), true);
            }
            if (Id == "JK67" && _arrow != null)
            {
                await power.BeforeSideTurnEnd(_context, MegaCrit.Sts2.Core.Combat.CombatSide.Player, [player.Creature]);
            }
            if (Id == "JA87")
            {
                if (Enhanced)
                {
                    await Play(await Add(Id, upgrade: !upgraded));
                    var second = await Add("JB02");
                    var unselected = await Add("JB02");
                    selection.Preferred = second;
                    Check("混合版本按可选张数叠层", power.Amount == 2 && power.DisplayAmount == 2, true);
                    var description = power.HoverTips.OfType<HoverTip>().First().Description;
                    var powerText = Regex.Replace(description, @"\[[^\]]+\]", "");
                    Check("叠加提示与层数一致", powerText, "在你的回合结束时，可以将2张手牌作为3回合的飞矢打出。");

                    selection.Limit = 0;
                    await power.BeforeFlush(_context, player);
                    Check("可零张确认", selection.PickRequests.SequenceEqual([(0, 2)]) && ArrowCombat.Deployed.Count == 0, true);
                    selection.PickRequests.Clear();
                    selection.Limit = int.MaxValue;
                    await power.BeforeFlush(_context, player);
                    Check("叠层只开启一次多选", selection.PickRequests.SequenceEqual([(0, 2)]), true);
                    Check("选中原牌均部署为三回合飞矢",
                        ArrowCombat.Find(_selected!)?.Remaining == 3 && ArrowCombat.Find(second)?.Remaining == 3, true);
                    Check("第三张手牌保持可用", unselected.Pile?.Type, PileType.Hand);
                }
                else
                {
                    await power.BeforeFlush(_context, player);
                    if (_selected != null) Check("回合末手牌布置", ArrowCombat.Find(_selected)?.Remaining, 3);
                    else Check("空手牌不弹选择", selection.PickRequests.Count, 0);
                }
            }
            if (Id == "JA22")
            {
                var arrow = await Add("JA38");
                await Play(arrow); await Finish(arrow);
                Check("飞矢完成返回同一手牌", arrow.Pile?.Type, PileType.Hand);
                var exhausted = await Add("JA81B");
                await Play(exhausted); await Finish(exhausted);
                Check("消耗优先于返回手牌", exhausted.Pile?.Type, PileType.Exhaust);
            }
            if (Id == "JA105")
            {
                Check("加速能力说明的触发时点", power.Description.GetFormattedText().Contains("打出"), true);
                var arrow = await Add("JB03");
                await Play(arrow);
                Check("新飞矢初始加速", ArrowCombat.Find(arrow)?.Remaining, 1);
                if (ArrowCombat.Find(arrow) != null) await Finish(arrow);
                Check("加速赋予消耗", arrow.Pile?.Type, PileType.Exhaust);
                if (Enhanced)
                {
                    await Play(await Add("JA105", upgrade: !upgraded));
                    if (_arrow != null) Check("再次安装保持旧飞矢计数", ArrowCombat.Find(_arrow)?.Remaining, 3);
                    int hp = _enemies[0].CurrentHp;
                    var shortArrow = await Add("JA38");
                    await Play(shortArrow);
                    Check("多层加速使新飞矢立即完成", ArrowCombat.Find(shortArrow) == null, true);
                    Check("立即完成的伤害", hp - _enemies[0].CurrentHp, 18);
                    Check("立即完成后消耗", shortArrow.Pile?.Type, PileType.Exhaust);
                    var material = await Add("JB01");
                    HandArrow.Adapt(material);
                    hp = _enemies[0].CurrentHp;
                    await Play(material);
                    Check("三回合改编飞矢按新打出立即完成", ArrowCombat.Find(material) == null, true);
                    Check("改编飞矢立即完成的伤害", hp - _enemies[0].CurrentHp, 6);
                    Check("改编飞矢完成后消耗", material.Pile?.Type, PileType.Exhaust);
                }
            }
            if (Id == "U_CARD_008")
            {
                int before = player.Deck.Cards.Count;
                await KnowledgeProgress.WonCombat();
                Check("胜利永久故事数量", player.Deck.Cards.Count - before, 1);
                await KnowledgeProgress.WonCombat();
                Check("胜利回调幂等", player.Deck.Cards.Count - before, 1);
            }
            if (Id == "JK27")
            {
                await ClearCards();
                var drawn = await Add("JK11B", PileType.Draw);
                var partner = await Add("JK11", PileType.Draw);
                var unrelated = await Add("JB02", PileType.Draw);
                await CardPileCmd.Draw(_context, player);
                Check("只抽到知识牌时不触发关联阅读", partner.Pile?.Type, PileType.Draw);
                Check("关联阅读保留原实例", drawn.Pile?.Type, PileType.Hand);
                await Play(drawn);
                Check("打出知识牌时抽取直接关联", partner.Pile?.Type, PileType.Hand);
                Check("关联阅读隔离无关牌", unrelated.Pile?.Type, PileType.Draw);
            }
            if (Id == "JZ05")
            {
                await Play(await Add("JB01"));
                Check("即兴首次事件生成一张", ArrowCombat.Deployed.Count, 1);
                await Play(await Add("JB01"));
                Check("即兴本回合次数上限", ArrowCombat.Deployed.Count, upgraded ? 2 : 1);
            }
            if (Id == "JA96" && _arrow != null)
            {
                await TestGameApi.Damage(_context, player.Creature, 1, ValueProp.Move, _enemies[0]);
                Check("受到攻击后敌人飞矢加速", ArrowCombat.Find(_arrow)?.Remaining, 2);
            }
        }
        if (Id == "JH19")
        {
            player.PlayerCombatState!.Energy = Empty ? 1 : 10;
            int hp = _enemies[0].CurrentHp;
            var attack = await Add("JB01");
            await Play(attack);
            Check("付费重放伤害", hp - _enemies[0].CurrentHp, Empty ? 6 : 12);
            Check("付费重放能量", player.PlayerCombatState.Energy, Empty ? 0 : 8);
        }
        if (Id == "U_CARD_009" && Enhanced) await CheckMatching();
        if (Id == "U_CARD_010" && Enhanced) await CheckCycle(selection);
        if (Id == "JK137")
        {
            selection.Choice = "JUNNA_NOTES_ENERGY";
            int before = player.PlayerCombatState!.Energy;
            await Play(await Add(Id, upgrade: upgraded));
            Check("手札选择能量分支", player.PlayerCombatState.Energy - before, upgraded ? 3 : 2);
            selection.Choice = null;
        }
        if (Id == "JS33")
        {
            selection.Choice = "JUNNA_PREPARE_KNOWLEDGE";
            int eligible = player.PlayerCombatState!.DrawPile.Cards.Count(CardCatalog.IsKnowledge);
            int hand = player.PlayerCombatState.Hand.Cards.Count;
            await Play(await Add(Id, upgrade: upgraded));
            Check("整备选择知识分支", player.PlayerCombatState.Hand.Cards.Count - hand,
                Math.Min(eligible, Math.Min(upgraded ? 3 : 2, CardPile.MaxCardsInHand - hand)));
        }
        if (Id is "JA104" or "JA119" && _arrow != null)
        {
            selection.Choice = "JUNNA_ARROW_TARGET_ENEMY";
            int remaining = ArrowCombat.Find(_arrow)!.Remaining;
            await Play(await Add(Id, upgrade: upgraded));
            Check("选择敌人飞矢分支", ArrowCombat.Find(_arrow)?.Remaining, remaining - 1);
        }
        if (Enhanced && definition.Knowledge)
        {
            var companions = KnowledgeCombat.Group(_source)?.Members.ToArray() ?? [];
            Check("知识组牌名有效", companions.All(member => CardCatalog.Get(member.Id).Id == member.Id), true);
            await CheckKnowledgeCombination();
        }
        if (Enhanced && Id != "U_CARD_288" && Regex.Match(definition.Text, @"闪耀(\d+)") is { Success: true } shine)
            await CheckLastShine(int.Parse(shine.Groups[1].Value));
        if (Enhanced && Id == "JA82")
        {
            await ClearCards();
            var one = await Add(Id, upgrade: upgraded);
            player.PlayerCombatState!.Energy = 1;
            await Play(one);
            Check("X等于一的流星数量", ArrowCombat.Deployed.Count, 1);
            Check("X等于一恰好支付", player.PlayerCombatState.Energy, 0);
        }
        if (Enhanced && Id == "JK82")
        {
            await ClearCards();
            var learning = await Add(Id);
            await CardUpgrades.Upgrade(learning, MegaCrit.Sts2.Core.Nodes.CommonUi.CardPreviewStyle.None);
            await CardUpgrades.Upgrade(learning, MegaCrit.Sts2.Core.Nodes.CommonUi.CardPreviewStyle.None);
            Check("连续升级等级", learning.CurrentUpgradeLevel, 2);
            Check("连续升级维持零费", CardActions.Cost(learning), 0);
            Check("每次升级单独生成新知", player.PlayerCombatState!.DrawPile.Cards.Count(card => CardCatalog.DesignId(card) == "JK82B"), 2);
            int before = player.PlayerCombatState.Energy;
            await Play(learning);
            Check("连续升级后的能量", player.PlayerCombatState.Energy - before, 4);
        }
        if (Enhanced && !IsQuest && Id != "U_CARD_225")
        {
            await CheckAdaptedCard();
            if (definition.Type == "飞矢") await CheckArrowCombination();
            if (Id == "JK314") await CheckDesirePile();
        }
        if (variant == "normal") await CheckCurrentPoolEffects(selection);
    }

    private async Task ClearCards()
    {
        foreach (var card in CardActions.All(player).Concat(player.PlayerCombatState!.PlayPile.Cards).Distinct().ToArray())
        { ArrowCombat.Cancel(card); await CardPileCmd.RemoveFromCombat(card, skipVisuals: true); }
    }

    private async Task ClearEffects()
    {
        await ClearCards();
        foreach (var power in player.Creature.Powers.ToArray()) await PowerCmd.Remove(power);
        await TestGameApi.LoseBlock(_context, player.Creature, player.Creature.Block, null);
        player.PlayerCombatState!.Energy = 40;
    }

    private async Task CheckAdaptedCard()
    {
        await ClearEffects();
        var card = await Add(Id, upgrade: upgraded);
        HandArrow.Adapt(card);
        if (Id == "JA81B") ((CatalogCard)card).SetGeneratedDamage(13);
        int hp = _enemies.Sum(enemy => enemy.CurrentHp);
        await Play(card);
        Check("与改编配合保留实际牌", ArrowCombat.Find(card)?.Card == card, true);
        Check("与改编配合等待三回合", ArrowCombat.Find(card)?.Remaining, 3);
        Check("改编后延迟伤害", _enemies.Sum(enemy => enemy.CurrentHp), hp);
        Check("改编后延迟格挡", player.Creature.Block, 0);
        await Finish(card);
        Check("改编完成后只有循环牌重新布置", ArrowCombat.Find(card) != null, Id is "JA67" or "U_CARD_031" or "U_CARD_227");
        if (Id == "U_CARD_047")
            Check("改编完成后获得两人的心跳力量", player.Creature.GetPower<StrengthPower>()?.Amount, upgraded ? 10 : 8);
        else if (definition.Type == "能力")
            CheckInstalledPower("改编能力在完成时安装");
        if (Regex.IsMatch(definition.Text, @"闪耀\d+"))
            Check("改编牌闪耀仅扣一次", Shine.GetState(card)?.Remaining, Shine.GetState(card)!.Maximum - 1);
    }

    private void CheckInstalledPower(string label)
    {
        if (Id == "U_CARD_188")
        {
            Check($"{label}时显示流星加速回合数", player.Creature.GetPower<JunnaPowerU_CARD_188>()?.DisplayAmount, 1);
            Check($"{label}时显示流星增伤百分比", player.Creature.GetPower<JunnaMeteorDamagePower>()?.DisplayAmount, upgraded ? 50 : 25);
            return;
        }

        if (Id is "U_CARD_226" or "U_CARD_229")
        {
            int? amount = Id == "U_CARD_226" ? player.Creature.GetPower<JunnaPreciousMemoriesPower>()?.Amount
                : player.Creature.GetPower<JunnaShareTogetherPower>()?.Amount;
            Check(label, amount, 1);
            return;
        }

        if (Id == "U_CARD_230")
        {
            Check(label, player.Creature.GetPower<JunnaSeverAttackDamagePower>()?.Amount, upgraded ? 4 : 3);
            return;
        }

        Check(label, CatalogPower.Has(player, Id), true);
    }

    private async Task CheckArrowCombination()
    {
        await ClearEffects();
        await Play(await Add("JA105"));
        await Play(await Add("JA22"));
        var card = await Add(Id, upgrade: upgraded);
        if (Id == "JA81B") ((CatalogCard)card).SetGeneratedDamage(13);
        int turns = HandArrow.Turns(card);
        await Play(card);
        var deployment = ArrowCombat.Find(card);
        Check("与加速配合打出即推进", deployment?.Remaining ?? 0, Math.Max(0, turns - 2));
        if (deployment != null)
        {
            await ArrowCombat.CopyAll(_context, player);
            var copy = ArrowCombat.Deployed.Single(arrow => arrow.Card != card);
            Check("星群复制保持倒计时", copy.Remaining, deployment.Remaining);
            Check("星群复制保持升级版本", copy.Card.IsUpgraded, upgraded);
            Check("星群复制保持消耗去向", copy.ExhaustAfterResolve, true);
            await Finish(card);
        }
        Check("加速飞矢完成时消耗优先于上弦", card.Pile?.Type, PileType.Exhaust);
    }

    private async Task CheckDesirePile()
    {
        await ClearEffects();
        using var single = KnowledgeCombat.SingleCard();
        var main = player.RunState.CreateCard(CardCatalog.Model(Id), player);
        if (upgraded) { main.UpgradeInternal(); main.FinalizeUpgradeInternal(); }
        int before = Shine.GetDepletedCards(player).Count(entry => entry.ModelId == CardCatalog.Model("JK122B").Id.ToString());
        var desires = Enumerable.Range(0, 4).Select(_ => player.RunState.CreateCard(CardCatalog.Model("JK122B"), player)).ToArray();
        var group = desires.Prepend(main).ToArray();
        foreach (var member in group) await CardPileCmd.Add(member, PileType.Deck, skipVisuals: true);
        var active = player.Creature.CombatState!.CloneCard(main);
        active.DeckVersion = main;
        await CardPileCmd.Add(active, PileType.Hand, skipVisuals: true);
        for (int index = 0; index < desires.Length; index++)
        {
            Shine.SetState(desires[index], 1, 3);
            var desire = player.Creature.CombatState.CloneCard(desires[index]);
            desire.DeckVersion = desires[index];
            Shine.SetState(desire, 1, 3);
            await CardPileCmd.Add(desire, PileType.Hand, skipVisuals: true);
            await Play(desire);
            Check("直接统计耗尽牌堆 " + (index + 1), DepletedPartnerCount(active), before + index + 1);
            await KnowledgeProgress.Depleted((CatalogCard)desire, new(desire, desires[index], player, "audit-repeat"));
            Check("重复回调不会改变耗尽牌堆数量 " + (index + 1), DepletedPartnerCount(active), before + index + 1);
        }
        int hp = _enemies[0].CurrentHp;
        await Play(active);
        Check("耗尽牌堆次数结算", hp - _enemies[0].CurrentHp, (upgraded ? 12 : 9) * (1 + before + desires.Length));
    }

    private static int DepletedPartnerCount(CardModel card) =>
        Shine.GetDepletedCards(card.Owner).Count(entry => entry.ModelId == CardCatalog.Model("JK122B").Id.ToString());

    private async Task CheckMatching()
    {
        int[][] configurations = [[7], [1, 3, 4], [3, 3, 4], [7, 7, 7], [3, 3, 3], [1, 1, 1], [0, 0]];
        int[] expectedCounts = [1, 3, 3, 3, 2, 1, 0];
        for (int index = 0; index < configurations.Length; index++)
        {
            await ClearCards();
            var candidates = new List<CardModel>();
            foreach (int mask in configurations[index])
            {
                var candidate = await Add("JB01", PileType.Draw, upgrade: true);
                if ((mask & 1) != 0) HandArrow.Adapt(candidate);
                if ((mask & 2) != 0) candidate.AddKeyword(JunnaKeywords.Knowledge);
                if ((mask & 4) != 0) Shine.SetState(candidate, 2, 3);
                candidates.Add(candidate);
            }
            var unrelated = await Add("JB02", PileType.Draw);
            var source = await Add(Id, upgrade: upgraded);
            player.PlayerCombatState!.Energy = 20;
            AuditObserver.Drawn.Clear();
            await Play(source);
            var actual = player.PlayerCombatState.Hand.Cards.ToArray();
            Check("多标签配置 " + string.Join(',', configurations[index]), actual.Length, expectedCounts[index]);
            Check("匹配保留实际实例和升级", actual.All(card => candidates.Contains(card) && card.IsUpgraded), true);
            Check("不抽无关牌", unrelated.Pile?.Type, PileType.Draw);
            Check("经过正常抽牌事件", AuditObserver.Drawn.Count, expectedCounts[index]);
        }
        await ClearCards();
        var blocked = await Add("JK133", PileType.Draw);
        var sourceBlocked = await Add(Id, upgrade: upgraded);
        await PowerCmd.Apply<NoDrawPower>(_context, player.Creature, 1, player.Creature, null);
        await Play(sourceBlocked);
        Check("禁止抽牌保留原牌", blocked.Pile?.Type, PileType.Draw);
        Check("禁止抽牌不入手", player.PlayerCombatState!.Hand.Cards.Count, 0);
        await PowerCmd.Remove(player.Creature.GetPower<NoDrawPower>()!);
    }

    private async Task CheckLastShine(int maximum)
    {
        await ClearCards();
        foreach (var power in player.Creature.Powers.ToArray()) await PowerCmd.Remove(power);
        using var single = KnowledgeCombat.SingleCard();
        var permanent = player.RunState.CreateCard(CardCatalog.Model(Id), player);
        if (upgraded) { permanent.UpgradeInternal(); permanent.FinalizeUpgradeInternal(); }
        await CardPileCmd.Add(permanent, PileType.Deck, skipVisuals: true);
        Shine.SetState(permanent, 1, maximum);
        var card = player.Creature.CombatState!.CloneCard(permanent);
        card.DeckVersion = permanent;
        Shine.SetState(card, 1, maximum);
        await CardPileCmd.Add(card, PileType.Hand, skipVisuals: true);
        player.PlayerCombatState!.Energy = 30;
        await Play(card);
        if (ArrowCombat.Find(card) != null)
            Check("最后一次闪耀布置阶段保留预算", Shine.GetState(card)?.Remaining, 1);
        await Finish(card);
        Check("最后一次完整结算耗尽", Shine.GetState(card)?.Remaining ?? 0, 0);
        Check("耗尽移除对应永久牌", player.Deck.Cards.Contains(permanent), false);
        Check("耗尽后清理布置", ArrowCombat.Find(card) == null, true);
    }

    private async Task CheckCycle(Selector selection)
    {
        await ClearCards();
        foreach (var power in player.Creature.Powers.ToArray()) await PowerCmd.Remove(power);
        player.PlayerCombatState!.Energy = 20;
        var source = await Add(Id, upgrade: upgraded);
        await Play(source);
        var cycle = player.Creature.Powers.OfType<CatalogPower>().Single();
        AuditObserver.Drawn.Clear();
        player.PlayerCombatState.IncrementTurnNumber();
        await cycle.AfterPlayerTurnStart(_context, player);
        var arrow = await Add("JA38", PileType.Draw, upgrade: true);
        var knowledge = await Add("JK11", PileType.Draw);
        player.PlayerCombatState.IncrementTurnNumber();
        await cycle.AfterPlayerTurnStart(_context, player);
        Check("空知识阶段仍推进到飞矢", arrow.Pile?.Type, PileType.Hand);
        Check("取牌保留升级", arrow.IsUpgraded, true);
        Check("非当前类别保持抽牌堆", knowledge.Pile?.Type, PileType.Draw);
        await Play(await Add(Id));
        var smart = cycle.SmartDescription;
        cycle.DynamicVars.AddTo(smart);
        string rendered = Regex.Replace(smart.GetFormattedText(), @"\[[^\]]+\]", "");
        Check("独立循环叠加说明保持每次一张", rendered.Contains("选择2张"), false);
        Check("独立循环叠加说明显示两个当前类别", Regex.Matches(rendered, @"选择1张").Count, 2);
        int before = player.PlayerCombatState.Hand.Cards.Count;
        player.PlayerCombatState.IncrementTurnNumber();
        await cycle.AfterPlayerTurnStart(_context, player);
        Check("新安装独立从知识开始", knowledge.Pile?.Type, PileType.Hand);
        Check("已有实例无闪耀时不取其他类别", player.PlayerCombatState.Hand.Cards.Count - before, 1);
        var pending = await Add("JF13", PileType.Draw, upgrade: true);
        while (player.PlayerCombatState.Hand.Cards.Count < CardPile.MaxCardsInHand) await Add("JB02");
        await PowerCmd.Apply<NoDrawPower>(_context, player.Creature, 1, player.Creature, null);
        player.PlayerCombatState.IncrementTurnNumber();
        await cycle.AfterPlayerTurnStart(_context, player);
        Check("满手牌保持目标", pending.Pile?.Type, PileType.Draw);
        await CardPileCmd.RemoveFromCombat(player.PlayerCombatState.Hand.Cards[0], skipVisuals: true);
        player.PlayerCombatState.IncrementTurnNumber();
        await cycle.AfterPlayerTurnStart(_context, player);
        Check("直接移牌不受禁止抽牌影响", pending.Pile?.Type, PileType.Hand);
        Check("循环检索不产生抽牌事件", AuditObserver.Drawn.Count, 0);

        await ClearCards();
        await PowerCmd.Remove(cycle);
        await Play(await Add(Id, upgrade: upgraded));
        await Play(await Add(Id, upgrade: !upgraded));
        cycle = player.Creature.Powers.OfType<CatalogPower>().Single();
        for (int i = 0; i < 3; i++) await Add("JK11", PileType.Draw);
        selection.PickRequests.Clear();
        player.PlayerCombatState.IncrementTurnNumber();
        await cycle.AfterPlayerTurnStart(_context, player);
        Check("同阶段只开启一次知识多选", selection.PickRequests.SequenceEqual([(2, 2)]), true);
        Check("同阶段取两张知识牌", player.PlayerCombatState.Hand.Cards.Count, 2);
        Check("未选知识牌保持在抽牌堆", player.PlayerCombatState.DrawPile.Cards.Count, 1);

        for (int i = 0; i < 3; i++) await Add("JA38", PileType.Draw);
        while (player.PlayerCombatState.Hand.Cards.Count < CardPile.MaxCardsInHand - 1) await Add("JB02");
        selection.PickRequests.Clear();
        player.PlayerCombatState.IncrementTurnNumber();
        await cycle.AfterPlayerTurnStart(_context, player);
        Check("同阶段按剩余手牌容量缩减选择", selection.PickRequests.SequenceEqual([(1, 1)]), true);
        Check("只取一张飞矢牌填满手牌", player.PlayerCombatState.Hand.Cards.Count(CardCatalog.IsArrow), 1);
    }

    private async Task CheckKnowledgeCombination()
    {
        await ClearCards();
        foreach (var power in player.Creature.Powers.ToArray()) await PowerCmd.Remove(power);
        player.PlayerCombatState!.Energy = 99;
        foreach (string id in new[] { "JK235", "JK260" }) await Play(await Add(id));
        var source = await Add(Id, upgrade: upgraded);
        int hp = _enemies.Sum(enemy => enemy.CurrentHp);
        await Play(source);
        Check("配合知识的力量首次触发", player.Creature.GetPower<StrengthPower>()?.Amount, 2);
        Check("配合教科书造成伤害", hp - _enemies.Sum(enemy => enemy.CurrentHp) >= 3, true);
        var other = await Add("JK49B");
        await Play(other);
        Check("同回合知识力量上限", player.Creature.GetPower<StrengthPower>()?.Amount, 2);
        player.PlayerCombatState.IncrementTurnNumber();
        await Play(await Add("JK49B"));
        Check("下回合知识力量刷新", player.Creature.GetPower<StrengthPower>()?.Amount, 4);
    }
}

[CustomID("JUNNA_AUDIT_OBSERVER")]
#if STS2_BETA
public sealed class AuditObserver : AbstractModel
#else
public sealed class AuditObserver : SingletonModel
#endif
{
    internal static readonly List<CardModel> Drawn = [];
    internal static int? StarburstEnergyAtDamage;

    public override Task AfterDamageGiven(PlayerChoiceContext context, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (cardSource is JunnaCardU_CARD_032 starburst)
            StarburstEnergyAtDamage = starburst.Owner.PlayerCombatState!.Energy;
        return Task.CompletedTask;
    }

    public override bool ShouldReceiveCombatHooks => true;
    public override Task AfterCardDrawn(PlayerChoiceContext context, CardModel card, bool fromHandDraw)
    {
        Drawn.Add(card);
        return Task.CompletedTask;
    }
}

internal static class AuditNumber
{
    internal static int ValueAsInt(this Group group) => int.Parse(group.Value);
}
