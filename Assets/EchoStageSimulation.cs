using UnityEngine;

internal sealed class EchoStageSimulation
{
    internal const float Size = .65f;
    internal const int DelaySteps = 250;
    private const float Half = Size * .5f;
    private const float Epsilon = .0001f;
    private const float StepSeconds = .02f;
    private const float Acceleration = 21f;
    private const float JumpSpeed = 8.9f;
    private const float MoveSpeed = 6.35f;
    private const float ShuttleSpeed = 4.15f;
    private const float ShuttleChargeTime = .48f;

    internal readonly struct Frame
    {
        internal readonly Vector2 Position;
        internal readonly Vector2 Gravity;
        internal readonly bool Footstep;

        internal Frame(Vector2 position, Vector2 gravity, bool footstep = false)
        {
            Position = position;
            Gravity = gravity;
            Footstep = footstep;
        }
    }

    private readonly Frame[] history = new Frame[DelaySteps];
    private int nextFrame;
    private float fallSpeed;
    private int ticksSinceStart;
    private bool grounded;
    private float stride;
    private float shuttleOffset;
    private float shuttleCharge;

    internal int Chapter { get; private set; }
    internal EchoStageLayout Layout => EchoStageLayout.Chapters[Chapter];
    internal bool PlayerFootstep { get; private set; }

    internal Vector2 Player { get; private set; }
    internal Vector2 Gravity { get; private set; }
    internal Frame Echo { get; private set; }
    internal int Checkpoint { get; private set; }
    internal bool Riding { get; private set; }
    internal bool EchoVisible => ticksSinceStart >= DelaySteps;
    internal bool WoodGatePassed { get; private set; }
    internal bool EchoOnWoodPlate => EchoVisible && Layout.HasWoodGate &&
        OnSwitch(Echo.Position, Echo.Gravity, Layout.WoodPlate, Vector2.down);
    internal bool PlayerOnWoodPlate => Layout.HasWoodGate && OnSwitch(Player, Gravity, Layout.WoodPlate, Vector2.down);
    internal bool WoodGateOpen => WoodGatePassed || EchoOnWoodPlate || PlayerOnWoodPlate;
    internal bool InClimbLane => Layout.ClimbLane.width > 0 && Player.x >= Layout.ClimbLane.xMin && Player.x <= Layout.ClimbLane.xMax;
    internal bool InsideGravityField => Layout.GravityField.Contains(Player);
    internal bool ExitGateOpen { get; private set; }
    internal bool RidingShuttle { get; private set; }
    internal bool ShuttleMoving { get; private set; }
    private float ShuttleDistance => Layout.ShuttleDestination - Layout.Shuttle.x;
    internal bool ShuttleArrived => Layout.HasShuttle && shuttleOffset >= ShuttleDistance;
    internal Rect ShuttleBounds => new Rect(Layout.Shuttle.x + shuttleOffset, Layout.Shuttle.y, Layout.Shuttle.width, Layout.Shuttle.height);
    private Vector2 EchoSwitchDirection => Layout.EchoSwitchOnCeiling ? Vector2.up : Vector2.down;
    internal bool EchoOnSwitch => EchoVisible && OnSwitch(Echo.Position, Echo.Gravity, Layout.EchoSwitch, EchoSwitchDirection);
    internal bool PlayerOnEchoSwitch => OnSwitch(Player, Gravity, Layout.EchoSwitch, EchoSwitchDirection);
    internal bool PlayerOnSwitch => !Layout.HasShuttle && OnSwitch(Player, Gravity, Layout.PlayerSwitch, Vector2.down);
    internal bool Cleared { get; private set; }

    internal EchoStageSimulation()
    {
        Reset();
    }

    internal void LoadChapter(int chapter)
    {
        Chapter = chapter;
        Reset();
    }

    internal void Reset()
    {
        Checkpoint = 0;
        WoodGatePassed = !Layout.HasWoodGate;
        ExitGateOpen = false;
        Respawn();
    }

    internal void Respawn()
    {
        Player = Layout.Checkpoints[Checkpoint];
        Gravity = Vector2.down;
        fallSpeed = 0f;
        grounded = true;
        Riding = RidingShuttle = Cleared = PlayerFootstep = false;
        ShuttleMoving = false;
        shuttleOffset = shuttleCharge = 0f;
        if (Layout.HasShuttle)
        {
            bool beyondCrossing = Player.x >= Layout.ShuttleDestination;
            shuttleOffset = beyondCrossing ? ShuttleDistance : 0f;
            ExitGateOpen = beyondCrossing;
        }
        stride = 0f;
        ticksSinceStart = Chapter == 0 && Checkpoint == 0 ? 0 : DelaySteps;
        nextFrame = 0;
        Echo = new Frame(Player, Gravity);
        for (int i = 0; i < history.Length; i++) history[i] = Echo;
    }

    internal bool ToggleGravity(Vector2 selected)
    {
        if (!InsideGravityField || Cleared) return false;
        SetGravity(Gravity == selected ? Vector2.down : selected);
        return true;
    }

    private void SetGravity(Vector2 gravity)
    {
        if (gravity == Gravity) return;
        Gravity = gravity;
        fallSpeed = 0f;
        grounded = Riding = RidingShuttle = false;
    }

    internal bool Tick(float horizontalInput, bool jump)
    {
        if (Cleared) return false;

        if (!EchoVisible) ticksSinceStart++;
        Vector2 previousPlayer = Player;
        Frame previousEcho = Echo;
        Echo = history[nextFrame];
        Vector2 echoMovement = Echo.Position - previousEcho.Position;

        AdvanceShuttle(jump);
        if (Riding && !jump)
        {
            Move(Vector2.right, echoMovement.x, false);
            Move(Vector2.up, echoMovement.y, false);
        }
        if (EchoVisible) SeparateFromEcho(previousEcho.Position, echoMovement);

        if (jump && grounded) fallSpeed = -JumpSpeed;
        fallSpeed = Mathf.Min(fallSpeed + Acceleration * StepSeconds, 16f);
        if (Gravity.x == 0)
            Move(Vector2.right, horizontalInput * MoveSpeed * StepSeconds, true);
        float gravityTravelSpeed = fallSpeed;
        if (Gravity.x != 0 && horizontalInput != 0 && fallSpeed >= 0)
        {
            // A horizontal input sets the screen direction even while gravity pulls sideways.
            gravityTravelSpeed = horizontalInput * Gravity.x * MoveSpeed;
            fallSpeed = 0f;
        }
        bool touched = Move(Gravity, gravityTravelSpeed * StepSeconds, true);
        grounded = touched && gravityTravelSpeed >= 0;
        if (touched) fallSpeed = 0f;
        Riding = EchoVisible && grounded && Gravity.x == 0 && OnEcho();
        if (!InsideGravityField) SetGravity(Vector2.down);
        if (EchoOnWoodPlate && Player.x > Layout.WoodGate.xMin)
            WoodGatePassed = true;

        bool aboveClimb = Layout.ClimbLane.width > 0 &&
            Player.x >= Layout.ClimbLane.xMin - 1.3f && Player.x <= Layout.ClimbLane.xMax + 2.3f;
        bool aboveStage = Player.y > 11.8f && !aboveClimb;
        if (Player.y < -3.1f || aboveStage || Player.x < -1.8f || Player.x > Layout.WorldEnd + .8f)
        {
            Respawn();
            return true;
        }

        if (grounded && !Riding && Gravity == Vector2.down)
        {
            for (int i = Checkpoint + 1; i < Layout.Checkpoints.Length; i++)
            {
                Vector2 range = Layout.CheckpointRanges[i];
                if (Player.x >= range.x && Player.x <= range.y && Mathf.Abs(Player.y - Layout.Checkpoints[i].y) < .02f)
                    Checkpoint = i;
            }
        }

        if (Layout.HasShuttle)
            UpdateShuttleControls();
        else if (EchoOnSwitch && PlayerOnSwitch)
            ExitGateOpen = true;
        Cleared = WoodGatePassed && ExitGateOpen && Layout.Exit.Contains(Player);
        PlayerFootstep = false;
        if (grounded && Gravity.x == 0 && Mathf.Abs(horizontalInput) > Epsilon)
        {
            stride += Mathf.Abs(Player.x - previousPlayer.x);
            if (stride >= .9f)
            {
                stride -= .9f;
                PlayerFootstep = true;
            }
        }
        history[nextFrame] = new Frame(Player, Gravity, PlayerFootstep);
        nextFrame = (nextFrame + 1) % history.Length;
        return false;
    }

    private void AdvanceShuttle(bool jump)
    {
        if (!ShuttleMoving) return;
        float next = Mathf.MoveTowards(shuttleOffset, ShuttleDistance, ShuttleSpeed * StepSeconds);
        if (RidingShuttle && !jump)
            Move(Vector2.right, next - shuttleOffset, true);

        shuttleOffset = next;
        if (ShuttleArrived)
        {
            ShuttleMoving = false;
            ExitGateOpen = true;
        }
    }

    private void UpdateShuttleControls()
    {
        Rect platform = ShuttleBounds;
        RidingShuttle = grounded && !Riding && Gravity == Vector2.down &&
            Mathf.Abs(Player.y - Half - platform.yMax) < .002f &&
            Player.x + Half > platform.xMin + Epsilon && Player.x - Half < platform.xMax - Epsilon;
        if (ShuttleMoving || ShuttleArrived) return;
        shuttleCharge = EchoOnSwitch ? Mathf.Min(ShuttleChargeTime, shuttleCharge + StepSeconds) : 0f;
        if (RidingShuttle && shuttleCharge >= ShuttleChargeTime)
            ShuttleMoving = true;
    }

    internal Vector2 PastPosition(int ticksAgo)
    {
        int index = (nextFrame + history.Length - 1 - ticksAgo) % history.Length;
        return history[index].Position;
    }

    private static bool OnSwitch(Vector2 position, Vector2 gravity, Rect plate, Vector2 direction)
    {
        float height = direction == Vector2.up ? plate.yMax - Half : plate.yMin + Half;
        return gravity == direction && position.x >= plate.xMin && position.x <= plate.xMax &&
            Mathf.Abs(position.y - height) < .025f;
    }

    private static Rect GateWall(Rect gate) => Rect.MinMaxRect(gate.xMin, gate.yMin, gate.xMax, 12.3f);

    private bool OnEcho()
    {
        Vector2 offset = Echo.Position - Player;
        Vector2 tangent = new Vector2(Gravity.y, -Gravity.x);
        return Mathf.Abs(Vector2.Dot(offset, Gravity) - Size) < .002f &&
            Mathf.Abs(Vector2.Dot(offset, tangent)) < Size - Epsilon;
    }

    private bool Move(Vector2 axis, float distance, bool includeEcho)
    {
        if (Mathf.Abs(distance) < Epsilon) return false;

        Vector2 direction = distance < 0 ? -axis : axis;
        float limit = Mathf.Abs(distance);
        foreach (Rect block in Layout.Ground) limit = ClampTravel(block, direction, limit);
        foreach (Rect block in Layout.Platforms) limit = ClampTravel(block, direction, limit);
        if (!WoodGateOpen) limit = ClampTravel(GateWall(Layout.WoodGate), direction, limit);
        if (!ExitGateOpen) limit = ClampTravel(GateWall(Layout.ExitGate), direction, limit);
        if (Layout.HasShuttle) limit = ClampTravel(ShuttleBounds, direction, limit);
        if (includeEcho && EchoVisible) limit = ClampTravel(Body(Echo.Position), direction, limit);
        Player += direction * limit;
        return limit < Mathf.Abs(distance) - Epsilon;
    }

    private float ClampTravel(Rect rect, Vector2 direction, float distance)
    {
        float gap;
        if (direction.x != 0)
        {
            if (Player.y + Half <= rect.yMin + Epsilon || Player.y - Half >= rect.yMax - Epsilon)
                return distance;
            gap = direction.x > 0 ? rect.xMin - (Player.x + Half) : Player.x - Half - rect.xMax;
        }
        else
        {
            if (Player.x + Half <= rect.xMin + Epsilon || Player.x - Half >= rect.xMax - Epsilon)
                return distance;
            gap = direction.y > 0 ? rect.yMin - (Player.y + Half) : Player.y - Half - rect.yMax;
        }

        return gap < -Epsilon ? distance : Mathf.Min(distance, Mathf.Max(0, gap));
    }

    private void SeparateFromEcho(Vector2 previousEcho, Vector2 movement)
    {
        if (movement.sqrMagnitude < Epsilon * Epsilon || !Body(Player).Overlaps(Body(Echo.Position)))
            return;

        Vector2 offset = Player - previousEcho;
        if (Mathf.Abs(offset.x) >= Size - Epsilon && Mathf.Abs(movement.x) > Epsilon)
            PushFromEcho(Vector2.right, Mathf.Sign(offset.x));
        if (Mathf.Abs(offset.y) >= Size - Epsilon && Mathf.Abs(movement.y) > Epsilon)
            PushFromEcho(Vector2.up, Mathf.Sign(offset.y));
        if (!Body(Player).Overlaps(Body(Echo.Position))) return;

        // If a solid surface blocks the echo's push, move the rider to a free side.
        Vector2 tangent = Gravity.x == 0 ? Vector2.right : Vector2.up;
        float side = Vector2.Dot(Player - Echo.Position, tangent) < 0 ? -1f : 1f;
        Vector2 before = Player;
        PushFromEcho(tangent, side);
        if (!Body(Player).Overlaps(Body(Echo.Position))) return;
        Player = before;
        PushFromEcho(tangent, -side);
    }

    private void PushFromEcho(Vector2 axis, float side)
    {
        float offset = Vector2.Dot(Player - Echo.Position, axis);
        Move(axis, side * (Size + Epsilon) - offset, false);
    }

    private static Rect Body(Vector2 center)
    {
        return new Rect(center.x - Half, center.y - Half, Size, Size);
    }
}
