using System.Threading.Tasks;

namespace clib.Internal;

internal interface INavigationIPC {
    bool IsAvailable { get; }

    bool IsReady { get; }
    float BuildProgress { get; }
    Task<List<Vector3>>? Pathfind(Vector3 start, Vector3 end, bool fly);
    Task<List<Vector3>>? PathfindWithTolerance(Vector3 start, Vector3 end, bool fly, float range);
    bool PathfindInProgress { get; }

    bool MoveTo(List<Vector3> waypoints, bool fly);

    Vector3? NearestPoint(Vector3 position, float halfExtentXZ = 5, float halfExtentY = 5);
    Vector3? NearestPointReachable(Vector3 position, float halfExtentXZ = 5, float halfExtentY = 5);
    Vector3? PointOnFloor(Vector3 position, bool allowUnlandable = false, float halfExtentXZ = 5);
    Vector3? FlagToPoint();

    void Stop();
    bool IsRunning();
    float GetTolerance();

    bool PathfindAndMoveTo(Vector3 destination, bool allowFlying = false);
    bool PathfindAndMoveCloseTo(Vector3 destination, bool allowFlying, float range);
    bool PathfindingInProgress { get; }
}
