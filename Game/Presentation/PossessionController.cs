using FantasyWorld.Simulation;
using Game.Integration;
using Godot;

namespace Game.Presentation;

// T020: P takes over the selected creature, X leaves it. While inside: WASD walks, E eats or drinks (whichever is more
// pressing), R attacks, T casts Firebolt, H heals, Y feeds an animal, Z rests. The nearest valid target is chosen by the
// simulation. Everything is an ordinary Player command; this node never edits the world.
public partial class PossessionController : Node
{
    [Export] public NodePath BridgePath = "../SimulationBridge";
    [Export] public NodePath ObserverPath = "../Observer";
    [Export] public NodePath GodPath = "../GodTools";
    [Export] public NodePath FeedPath = "../UI/Feed";
    [Export] public NodePath LabelPath = "../UI/PlayerLabel";

    private SimulationBridge bridge = null!;
    private ObserverController observer = null!;
    private GodTools god = null!;
    private EventFeed? feed;
    private Label? label;
    private long held;

    public override void _Ready()
    {
        bridge = GetNode<SimulationBridge>(BridgePath);
        observer = GetNode<ObserverController>(ObserverPath);
        god = GetNode<GodTools>(GodPath);
        feed = GetNodeOrNull<EventFeed>(FeedPath);
        label = GetNodeOrNull<Label>(LabelPath);
        if (label is not null) UiStyle.Panel(label, 14);
    }

    public bool Take()
    {
        if (observer.SelectedId == 0) { feed?.Note("คลิกคนหรือสัตว์ก่อน แล้วค่อยกด P"); return false; }
        if (bridge.Details(observer.SelectedId) is { LifeState: LifeStates.Dead }) { feed?.Note("สวมร่างไม่ได้: ตายไปแล้ว"); return false; }
        return Report(bridge.PossessEntity(observer.SelectedId));
    }

    public void Leave() => Report(bridge.ReleaseBody());

    public void Walk(int dx, int dy)
    {
        if (!bridge.MovePending) bridge.MoveBody(dx, dy);
    }

    public void Act(PlayerVerb verb)
    {
        long target = 0;
        if (verb is PlayerVerb.Attack or PlayerVerb.Firebolt or PlayerVerb.Heal or PlayerVerb.Feed)
        {
            target = bridge.PlayerTarget(verb);
            if (target == 0) { feed?.Note($"{Names.Of(verb)}: ไม่มีเป้าหมายใกล้พอ"); return; }
        }
        Report(bridge.ActBody(verb, target));
    }

    private void EatOrDrink()
    {
        if (bridge.Details(held) is { } d) Act(d.Thirst > d.Hunger ? PlayerVerb.Drink : PlayerVerb.Eat);
    }

    private bool Report(CommandReceipt receipt)
    {
        if (receipt.Status == "Queued") return true;
        feed?.Note($"ทำไม่ได้: {Names.Refusal(receipt.Reason)}");
        return false;
    }

    public override void _Process(double delta)
    {
        // Walking refusals (too soon, a wall) are expected while a key is held; other refusals are worth a line.
        foreach (var (command, outcome) in bridge.PlayerOutcomesThisFrame)
            if (command is InteractCommand a && outcome.Kind == EventKinds.CommandRejected)
                feed?.Note($"{Names.Of(a.Verb)}: {Names.Of((CommandReason)outcome.Reason)}");

        long now = bridge.PossessedId;
        if (now != held)
        {
            held = now;
            god.Lock(held != 0);
            if (label is not null) label.Visible = held != 0;
        }
        if (held == 0) return;

        if (observer.SelectedId != held) observer.Select(held); // the camera stays with the body
        observer.SetFollow(true);
        if (Input.IsPhysicalKeyPressed(Key.W)) Walk(0, -1);
        else if (Input.IsPhysicalKeyPressed(Key.S)) Walk(0, 1);
        else if (Input.IsPhysicalKeyPressed(Key.A)) Walk(-1, 0);
        else if (Input.IsPhysicalKeyPressed(Key.D)) Walk(1, 0);

        if (label is not null && bridge.Details(held) is { } d)
            label.Text = $"คุณคือ{Names.Of(bridge, held)}  ·  สุขภาพ {d.Health / 10_000}%  ความหิว {d.Hunger / 10_000}%  ความกระหาย {d.Thirst / 10_000}%\n"
                + "WASD เดิน   E กิน/ดื่ม   R โจมตี   T ลูกไฟ   H รักษา   Y ให้อาหารสัตว์   Z พัก   X ออกจากร่าง";
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key) return;
        switch (key.PhysicalKeycode == Key.None ? key.Keycode : key.PhysicalKeycode)
        {
            case Key.P when held == 0: Take(); break;
            case Key.X when held != 0: Leave(); break;
            case Key.E when held != 0: EatOrDrink(); break;
            case Key.R when held != 0: Act(PlayerVerb.Attack); break;
            case Key.T when held != 0: Act(PlayerVerb.Firebolt); break;
            case Key.H when held != 0: Act(PlayerVerb.Heal); break;
            case Key.Y when held != 0: Act(PlayerVerb.Feed); break;
            case Key.Z when held != 0: Act(PlayerVerb.Rest); break;
            default: return;
        }
        GetViewport().SetInputAsHandled();
    }
}
