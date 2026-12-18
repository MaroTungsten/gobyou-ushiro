using UnityEngine;

internal sealed class EchoStageLayout
{
    internal const float LastToriiX = 38.175f;
    internal static readonly EchoStageLayout[] Chapters = { GatePath(), LanternSlope(), StreamCrossing(), Waymarkers(), LastTorii() };

    internal readonly string Title;
    internal readonly float WorldEnd;
    internal readonly Rect[] Ground;
    internal readonly Rect[] Platforms;
    internal readonly Vector2[] Checkpoints;
    internal readonly Vector2[] CheckpointRanges;
    internal readonly Rect WoodGate;
    internal readonly Rect WoodPlate;
    internal readonly Rect ClimbLane;
    internal readonly Rect GravityField;
    internal readonly Rect ExitGate;
    internal readonly Rect EchoSwitch;
    internal readonly Rect PlayerSwitch;
    internal readonly Rect Exit;
    internal readonly bool EchoSwitchOnCeiling;
    internal readonly Rect Shuttle;
    internal readonly float ShuttleDestination;

    private EchoStageLayout(string title, float worldEnd, Rect[] ground, Rect[] platforms,
        Vector2[] checkpoints, Vector2[] checkpointRanges, Rect exitGate, Rect echoSwitch, Rect playerSwitch,
        Rect exit, bool echoSwitchOnCeiling, Rect woodGate = default, Rect woodPlate = default,
        Rect climbLane = default, Rect gravityField = default, Rect shuttle = default, float shuttleDestination = 0f)
    {
        Title = title;
        WorldEnd = worldEnd;
        Ground = ground;
        Platforms = platforms;
        Checkpoints = checkpoints;
        CheckpointRanges = checkpointRanges;
        ExitGate = exitGate;
        EchoSwitch = echoSwitch;
        PlayerSwitch = playerSwitch;
        Exit = exit;
        EchoSwitchOnCeiling = echoSwitchOnCeiling;
        WoodGate = woodGate;
        WoodPlate = woodPlate;
        ClimbLane = climbLane;
        GravityField = gravityField;
        Shuttle = shuttle;
        ShuttleDestination = shuttleDestination;
    }

    internal bool HasWoodGate => WoodGate.width > 0;
    internal bool HasGravityField => GravityField.width > 0;
    internal bool HasShuttle => Shuttle.width > 0;

    private static EchoStageLayout GatePath()
    {
        const float foot = 1.2f, top = 6f, floor = 3.15f, ceiling = 7.1f, end = 58.6f;
        return new EchoStageLayout("夕暮れの裏参道", end,
            new[] { GroundColumn(-1.4f, 18f, 0), GroundColumn(18f, 22f, .45f),
                GroundColumn(22f, 28.85f, foot), GroundColumn(28.85f, 29.65f, 2.05f),
                GroundColumn(29.65f, 36.25f, top), GroundColumn(38.2f, end, floor) },
            new[] { Rect.MinMaxRect(29.3f, 4.28f, 29.75f, 4.9f), Ceiling(39.6f, 47.5f, ceiling),
                LeftWall(0), RightWall(end, floor) },
            new[] { Spawn(2.2f, 0), Spawn(26.35f, foot), Spawn(33.45f, top), Spawn(40.3f, floor) },
            new[] { Vector2.zero, new Vector2(22.4f, 28.75f), new Vector2(29.75f, 36.2f), new Vector2(38.6f, 50.15f) },
            Gate(54.05f, floor), UpperPlate(42.2f, 44.25f, ceiling), Plate(50.15f, 52.25f, floor),
            Rect.MinMaxRect(56.2f, floor, 57.8f, floor + 1.65f), true,
            Gate(11.85f, 0), Plate(5.55f, 7.25f, 0), Rect.MinMaxRect(23.8f, foot, 28.85f, top),
            Rect.MinMaxRect(39.6f, floor, 47.5f, ceiling));
    }

    private static EchoStageLayout LanternSlope()
    {
        const float end = 38.8f;
        return new EchoStageLayout("灯籠坂", end,
            new[] { GroundColumn(-1.4f, 12f, 0), GroundColumn(14.15f, 17.9f, .45f),
                GroundColumn(20.05f, 23.85f, .9f), GroundColumn(26f, end, 0) },
            new[] { LeftWall(0), RightWall(end, 0) },
            new[] { Spawn(2.2f, 0), Spawn(7.1f, 0) },
            new[] { Vector2.zero, new Vector2(5.6f, 11.9f) },
            Gate(34.75f, 0), Plate(8.15f, 10.35f, 0), Plate(29.9f, 32.25f, 0),
            Rect.MinMaxRect(36.8f, 0, 38.1f, 1.65f), false);
    }

    private static EchoStageLayout StreamCrossing()
    {
        const float dock = 1f, bank = .8f, end = 39.4f;
        return new EchoStageLayout("沢の渡し場", end,
            new[] { GroundColumn(-1.4f, 7.5f, 0), GroundColumn(9.4f, 17.8f, dock),
                GroundColumn(31.4f, end, bank) },
            new[] { LeftWall(0), RightWall(end, bank) },
            new[] { Spawn(2.2f, 0), Spawn(12.4f, dock), Spawn(33.6f, bank) },
            new[] { Vector2.zero, new Vector2(10.1f, 17.65f), new Vector2(31.8f, 35.2f) },
            Gate(35.6f, bank), Plate(13.45f, 15.2f, dock), default,
            Rect.MinMaxRect(37.4f, bank, 38.6f, bank + 1.65f), false,
            shuttle: Rect.MinMaxRect(17.85f, dock - .34f, 20.55f, dock), shuttleDestination: 29.65f);
    }

    private static EchoStageLayout Waymarkers()
    {
        const float foot = 1.3f, top = 6.1f, bank = 3.55f, end = 37.7f;
        return new EchoStageLayout("道しるべの石段", end,
            new[] { GroundColumn(-1.4f, 6.5f, 0), GroundColumn(8.2f, 11.9f, .7f),
                GroundColumn(11.9f, 17.9f, foot), GroundColumn(17.9f, 18.65f, 2.1f),
                GroundColumn(18.65f, 24.1f, top), GroundColumn(25.8f, end, bank) },
            new[] { Rect.MinMaxRect(18.32f, 4.4f, 18.75f, 4.9f), LeftWall(0), RightWall(end, bank) },
            new[] { Spawn(2.2f, 0), Spawn(15.4f, foot), Spawn(19.6f, top) },
            new[] { Vector2.zero, new Vector2(12.55f, 17.75f), new Vector2(18.9f, 24f) },
            Gate(34.55f, bank), Plate(20.25f, 22.65f, top), Plate(30.35f, 32.6f, bank),
            Rect.MinMaxRect(36.05f, bank, 36.95f, bank + 1.65f), false,
            climbLane: Rect.MinMaxRect(13.05f, foot, 17.9f, top));
    }

    private static EchoStageLayout LastTorii()
    {
        const float floor = 1.4f, ceiling = 5.85f, end = 49.4f;
        return new EchoStageLayout("夜の一の鳥居", end,
            new[] { GroundColumn(-1.4f, 5.6f, 0), GroundColumn(7.55f, 10.8f, .65f),
                GroundColumn(12.45f, 18.4f, floor), GroundColumn(26.1f, end, floor) },
            new[] { Ceiling(16.6f, 29.2f, ceiling), LeftWall(0), RightWall(end, floor) },
            new[] { Spawn(2.2f, 0), Spawn(15.8f, floor), Spawn(30.3f, floor) },
            new[] { Vector2.zero, new Vector2(13.3f, 18.3f), new Vector2(29.35f, 34.25f) },
            Gate(35.95f, floor), UpperPlate(25.45f, 27.85f, ceiling), Plate(32.05f, 34.2f, floor),
            Rect.MinMaxRect(44.65f, floor, 45.55f, floor + 1.65f), true,
            gravityField: Rect.MinMaxRect(16.6f, floor, 29.2f, ceiling));
    }

    private static Rect GroundColumn(float left, float right, float top)
    {
        return Rect.MinMaxRect(left, -3.45f, right, top);
    }

    private static Vector2 Spawn(float x, float floor) => new Vector2(x, floor + EchoStageSimulation.Size * .5f);
    private static Rect Plate(float left, float right, float y) => Rect.MinMaxRect(left, y, right, y + .09f);
    private static Rect UpperPlate(float left, float right, float y) => Rect.MinMaxRect(left, y - .09f, right, y);
    private static Rect Gate(float x, float y) => Rect.MinMaxRect(x, y, x + .75f, y + 3.1f);
    private static Rect Ceiling(float left, float right, float y) => Rect.MinMaxRect(left, y, right, y + .42f);
    private static Rect LeftWall(float floor) => Rect.MinMaxRect(-1.4f, -3.1f, -1f, floor + 2.5f);
    private static Rect RightWall(float end, float floor) => Rect.MinMaxRect(end - .4f, floor - .45f, end, floor + 2.8f);
}
