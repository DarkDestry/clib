using clib.Services;
using Dalamud.Plugin.Ipc;
using System.Threading;
using System.Threading.Tasks;

namespace clib.Internal;

internal class MappingTheRealmIPC : INavigationIPC {
    // mirrors MappingTheRealm.Ipc.MovementOptions, converted over IPC
    internal sealed record MovementOptions {
        public bool? ReplaceOwnRoute { get; init; }
    }

    private readonly ICallGateSubscriber<int> _apiVersion;
    private readonly ICallGateSubscriber<bool> _isReady;
    private readonly ICallGateSubscriber<(uint TerritoryId, bool GroundReady, bool FlightReady, bool JumpsReady, bool IsBuilding, float Progress)> _meshStatus;
    private readonly ICallGateSubscriber<Vector3, Vector3, bool, CancellationToken, Task<Vector3[]>> _calculatePath;
    private readonly ICallGateSubscriber<bool> _isPathfinding;

    private readonly ICallGateSubscriber<Vector3, float, float, Vector3?> _nearestPoint;
    private readonly ICallGateSubscriber<Vector3, bool, float, Vector3?> _floor;
    private readonly ICallGateSubscriber<Vector3?> _mapFlagPosition;

    private readonly ICallGateSubscriber<object> _stop;
    private readonly ICallGateSubscriber<Vector3[], bool, Task> _moveAlongPath;
    private readonly ICallGateSubscriber<bool> _isMoving;

    private readonly ICallGateSubscriber<Vector3, bool, MovementOptions, Task> _moveToWithOptions;
    private readonly ICallGateSubscriber<bool> _isPathingForCaller;

    public MappingTheRealmIPC() {
        _apiVersion = Svc.Interface.GetIpcSubscriber<int>("MappingTheRealm.ApiVersion");
        _isReady = Svc.Interface.GetIpcSubscriber<bool>("MappingTheRealm.IsReady");
        _meshStatus = Svc.Interface.GetIpcSubscriber<(uint, bool, bool, bool, bool, float)>("MappingTheRealm.GetMeshStatus");
        _calculatePath = Svc.Interface.GetIpcSubscriber<Vector3, Vector3, bool, CancellationToken, Task<Vector3[]>>("MappingTheRealm.CalculatePath");
        _isPathfinding = Svc.Interface.GetIpcSubscriber<bool>("MappingTheRealm.IsPathfinding");

        _nearestPoint = Svc.Interface.GetIpcSubscriber<Vector3, float, float, Vector3?>("MappingTheRealm.GetNearestPointOnMesh");
        _floor = Svc.Interface.GetIpcSubscriber<Vector3, bool, float, Vector3?>("MappingTheRealm.GetFloor");
        _mapFlagPosition = Svc.Interface.GetIpcSubscriber<Vector3?>("MappingTheRealm.GetMapFlagPosition");

        _stop = Svc.Interface.GetIpcSubscriber<object>("MappingTheRealm.Stop");
        _moveAlongPath = Svc.Interface.GetIpcSubscriber<Vector3[], bool, Task>("MappingTheRealm.MoveAlongPath");
        _isMoving = Svc.Interface.GetIpcSubscriber<bool>("MappingTheRealm.IsMoving");

        _moveToWithOptions = Svc.Interface.GetIpcSubscriber<Vector3, bool, MovementOptions, Task>("MappingTheRealm.MoveToWithOptions");
        _isPathingForCaller = Svc.Interface.GetIpcSubscriber<bool>("MappingTheRealm.IsPathingForCaller");
    }

    public bool IsAvailable => _apiVersion.HasFunction;

    public bool IsReady => _isReady.HasFunction && _isReady.InvokeFunc() && _meshStatus.InvokeFunc() is var status && (status.GroundReady || status.FlightReady);
    public float BuildProgress => _meshStatus.HasFunction && _meshStatus.InvokeFunc() is { IsBuilding: true } status ? Math.Max(status.Progress, 0f) : -1f;
    public Task<List<Vector3>>? Pathfind(Vector3 start, Vector3 end, bool fly)
        => _calculatePath.HasFunction ? ToList(_calculatePath.InvokeFunc(start, end, fly, CancellationToken.None)) : null;

    // no tolerance on MTR's side
    public Task<List<Vector3>>? PathfindWithTolerance(Vector3 start, Vector3 end, bool fly, float range) => Pathfind(start, end, fly);

    public bool PathfindInProgress => _isPathfinding.HasFunction && _isPathfinding.InvokeFunc();

    public bool MoveTo(List<Vector3> waypoints, bool fly) {
        if (!_moveAlongPath.HasFunction)
            return false;
        Observe(_moveAlongPath.InvokeFunc([.. waypoints], fly));
        return true;
    }

    public Vector3? NearestPoint(Vector3 position, float halfExtentXZ = 5, float halfExtentY = 5) => _nearestPoint.HasFunction ? _nearestPoint.InvokeFunc(position, halfExtentXZ, halfExtentY) : null;
    // no reachable-only query on MTR's side
    public Vector3? NearestPointReachable(Vector3 position, float halfExtentXZ = 5, float halfExtentY = 5) => NearestPoint(position, halfExtentXZ, halfExtentY);
    public Vector3? PointOnFloor(Vector3 position, bool allowUnlandable = false, float halfExtentXZ = 5) => _floor.HasFunction ? _floor.InvokeFunc(position, allowUnlandable, halfExtentXZ) : null;
    public Vector3? FlagToPoint() => _mapFlagPosition.HasFunction ? _mapFlagPosition.InvokeFunc() : null;

    public void Stop() {
        if (!_stop.HasAction)
            return;
        _stop.InvokeAction();
    }
    public bool IsRunning() => _isMoving.HasFunction && _isMoving.InvokeFunc();
    public float GetTolerance() => 0f;

    public bool PathfindAndMoveTo(Vector3 destination, bool allowFlying = false) {
        if (!_moveToWithOptions.HasFunction)
            return false;
        Observe(_moveToWithOptions.InvokeFunc(destination, allowFlying, new() { ReplaceOwnRoute = true }));
        return true;
    }

    // callers stop once within range
    public bool PathfindAndMoveCloseTo(Vector3 destination, bool allowFlying, float range) => PathfindAndMoveTo(destination, allowFlying);
    public bool PathfindingInProgress => _isPathingForCaller.HasFunction && _isPathingForCaller.InvokeFunc();

    private static async Task<List<Vector3>> ToList(Task<Vector3[]> path) => [.. await path];

    private static void Observe(Task route)
        => route.ContinueWith(t => IPluginLog.Get().Warning(t.Exception!, "MappingTheRealm route failed"), TaskContinuationOptions.OnlyOnFaulted);
}
