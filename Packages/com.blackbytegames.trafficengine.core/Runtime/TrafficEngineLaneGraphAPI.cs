// Copyright © Blackbyte Games
// TrafficEngine - DOTS bridge for LaneGraph integration
// All rights reserved.

using LaneGraph;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace TrafficEngine
{
    /// <summary>
    ///     Managed API for querying lane graph data from MonoBehaviours, GameObjects,
    ///     or any main-thread code that has access to the ECS <see cref="World"/>.
    /// </summary>
    /// <remarks>
    ///     Each method creates and disposes an <see cref="EntityQuery"/> internally.
    ///     Use for event-driven gameplay logic and one-off queries, not per-frame loops.
    ///     <para>
    ///         For Burst-compatible access from within <c>ISystem</c> or jobs, retrieve the
    ///         singleton directly and query the blob:
    ///         <code>
    ///             var data = SystemAPI.GetSingleton{TrafficLaneGraphData}();
    ///             if (!data.IsInitialized || !data.LaneGraphBlob.IsCreated) return;
    ///             float speed = data.LaneGraphBlob.Value.LaneBlobs[laneIndex].LaneSpeed;
    ///         </code>
    ///         <see cref="TrafficLaneGraphData"/> contains <c>BlobAssetReference</c> fields
    ///         which prevent it from being passed through BurstDirectCall entry points,
    ///         so Burst-compatible helpers cannot be provided here.
    ///     </para>
    /// </remarks>
    public static class TrafficEngineLaneGraphAPI
    {
        #region Readiness

        /// <summary>
        ///     Returns <c>true</c> when the lane graph singleton has been fully loaded.
        ///     Always check this before calling any other method.
        /// </summary>
        /// <param name="world">The ECS world containing the traffic simulation.</param>
        public static bool IsInitialized(World world)
        {
            if (!TryGetSingleton(world, out var data)) return false;
            return data is { IsInitialized: true, LaneGraphBlob: { IsCreated: true } };
        }

        /// <summary>
        ///     Returns the total number of lanes in the loaded lane graph,
        ///     or <c>0</c> if the system is not yet initialized.
        /// </summary>
        /// <param name="world">The ECS world containing the traffic simulation.</param>
        public static int GetLaneCount(World world)
        {
            if (!TryGetSingleton(world, out var data) || !data.IsInitialized) return 0;
            return data.LaneCount;
        }

        #endregion

        #region Static Lane Data

        /// <summary>
        ///     Retrieves the speed limit of a lane in metres per second.
        /// </summary>
        /// <param name="world">The ECS world containing the traffic simulation.</param>
        /// <param name="laneIndex">Zero-based lane index.</param>
        /// <param name="speedMps">Speed limit in m/s when the method returns <c>true</c>.</param>
        /// <returns><c>true</c> if the lane graph is ready and <paramref name="laneIndex"/> is valid.</returns>
        public static bool TryGetLaneSpeed(World world, int laneIndex, out float speedMps)
        {
            speedMps = 0f;
            if (!TryGetValidBlob(world, laneIndex, out var data)) return false;
            speedMps = data.LaneGraphBlob.Value.LaneBlobs[laneIndex].LaneSpeed;
            return true;
        }

        /// <summary>
        ///     Retrieves the width of a lane in metres.
        /// </summary>
        /// <param name="world">The ECS world containing the traffic simulation.</param>
        /// <param name="laneIndex">Zero-based lane index.</param>
        /// <param name="width">Lane width in metres when the method returns <c>true</c>.</param>
        /// <returns><c>true</c> if the lane graph is ready and <paramref name="laneIndex"/> is valid.</returns>
        public static bool TryGetLaneWidth(World world, int laneIndex, out float width)
        {
            width = 0f;
            if (!TryGetValidBlob(world, laneIndex, out var data)) return false;
            width = data.LaneGraphBlob.Value.LaneBlobs[laneIndex].LaneWidth;
            return true;
        }

        /// <summary>
        ///     Retrieves the total spline length of a lane in metres.
        /// </summary>
        /// <param name="world">The ECS world containing the traffic simulation.</param>
        /// <param name="laneIndex">Zero-based lane index.</param>
        /// <param name="length">Total lane length in metres when the method returns <c>true</c>.</param>
        /// <returns><c>true</c> if the lane graph is ready and <paramref name="laneIndex"/> is valid.</returns>
        public static bool TryGetLaneLength(World world, int laneIndex, out float length)
        {
            length = 0f;
            if (!TryGetValidBlob(world, laneIndex, out var data)) return false;
            length = data.LaneGraphBlob.Value.LaneBlobs[laneIndex].TotalLength;
            return true;
        }

        /// <summary>
        ///     Retrieves the classification tags of a lane.
        /// </summary>
        /// <param name="world">The ECS world containing the traffic simulation.</param>
        /// <param name="laneIndex">Zero-based lane index.</param>
        /// <param name="tags">Lane tags when the method returns <c>true</c>.</param>
        /// <returns><c>true</c> if the lane graph is ready and <paramref name="laneIndex"/> is valid.</returns>
        public static bool TryGetLaneTags(World world, int laneIndex, out LaneTags tags)
        {
            tags = LaneTags.None;
            if (!TryGetValidBlob(world, laneIndex, out var data)) return false;
            tags = TrafficLaneGraphUtility.ByteToLaneTags(
                data.LaneGraphBlob.Value.LaneBlobs[laneIndex].LaneTags);
            return true;
        }

        /// <summary>
        ///     Retrieves the traffic flow direction of a lane.
        /// </summary>
        /// <param name="world">The ECS world containing the traffic simulation.</param>
        /// <param name="laneIndex">Zero-based lane index.</param>
        /// <param name="direction">Lane direction when the method returns <c>true</c>.</param>
        /// <returns><c>true</c> if the lane graph is ready and <paramref name="laneIndex"/> is valid.</returns>
        public static bool TryGetLaneDirection(World world, int laneIndex, out LaneDirection direction)
        {
            direction = default;
            if (!TryGetValidBlob(world, laneIndex, out var data)) return false;
            direction = TrafficLaneGraphUtility.ByteToLaneDirection(
                data.LaneGraphBlob.Value.LaneBlobs[laneIndex].LaneDirection);
            return true;
        }

        /// <summary>
        ///     Returns <c>true</c> if the lane is flagged as an intersection lane.
        ///     The spawn system avoids placing vehicles on intersection lanes.
        /// </summary>
        /// <param name="world">The ECS world containing the traffic simulation.</param>
        /// <param name="laneIndex">Zero-based lane index.</param>
        public static bool IsIntersectionLane(World world, int laneIndex)
        {
            if (!TryGetValidBlob(world, laneIndex, out var data)) return false;
            return data.LaneGraphBlob.Value.LaneBlobs[laneIndex].IsIntersectionLane;
        }

        /// <summary>
        ///     Fills <paramref name="results"/> with all outgoing connections from the given lane.
        /// </summary>
        /// <param name="world">The ECS world containing the traffic simulation.</param>
        /// <param name="laneIndex">Zero-based lane index.</param>
        /// <param name="results">Caller-allocated list that will be cleared and populated.</param>
        /// <returns><c>true</c> if the lane graph is ready and <paramref name="laneIndex"/> is valid.</returns>
        public static bool TryGetLaneConnections(World world, int laneIndex,
            NativeList<LaneConnection> results)
        {
            results.Clear();
            if (!TryGetValidBlob(world, laneIndex, out var data)) return false;
            ref var connections = ref data.LaneGraphBlob.Value.LaneBlobs[laneIndex].Connections;
            for (int i = 0; i < connections.Length; i++)
                results.Add(connections[i]);
            return true;
        }

        #endregion

        #region Dynamic Lane State

        /// <summary>
        ///     Retrieves the current runtime state of a lane (e.g. green, red, stop sign).
        ///     Updated by <see cref="TrafficLaneGraphSingletonSystem"/> every traffic light cycle.
        /// </summary>
        /// <param name="world">The ECS world containing the traffic simulation.</param>
        /// <param name="laneIndex">Zero-based lane index.</param>
        /// <param name="laneState">Current <see cref="LaneState"/> when the method returns <c>true</c>.</param>
        /// <returns><c>true</c> if the lane graph is ready and <paramref name="laneIndex"/> is valid.</returns>
        public static bool TryGetLaneState(World world, int laneIndex, out LaneState laneState)
        {
            laneState = default;
            if (!TryGetSingleton(world, out var data)) return false;
            if (!data.IsInitialized || !data.LaneGraphStateBlob.IsCreated) return false;
            if ((uint)laneIndex >= (uint)data.LaneCount) return false;
            laneState = TrafficLaneGraphUtility.ByteToLaneState(
                data.LaneGraphStateBlob.Value.LaneStatesBlob[laneIndex]);
            return true;
        }

        #endregion

        #region Spatial Query

        /// <summary>
        ///     Finds the lane whose spline passes closest to <paramref name="worldPosition"/>
        ///     on the XZ plane, optionally filtered by <paramref name="filter"/> tags.
        /// </summary>
        /// <remarks>
        ///     O(n x p) search across all lane spline points. Not intended for per-frame hot paths.
        ///     Pass <see cref="LaneTags.None"/> to accept any lane type.
        /// </remarks>
        /// <param name="world">The ECS world containing the traffic simulation.</param>
        /// <param name="worldPosition">World-space search origin. Y component is ignored.</param>
        /// <param name="filter">Required lane tags. Pass <see cref="LaneTags.None"/> to accept any.</param>
        /// <param name="laneIndex">Zero-based index of the nearest lane when the method returns <c>true</c>.</param>
        /// <param name="distanceMeters">XZ distance in metres to the nearest point on the found lane.</param>
        /// <returns><c>true</c> if a matching lane was found.</returns>
        public static bool TryGetNearestLane(World world, float3 worldPosition,
            LaneTags filter, out int laneIndex, out float distanceMeters)
        {
            laneIndex      = -1;
            distanceMeters = float.MaxValue;
            if (!TryGetSingleton(world, out var data) || !data.IsInitialized) return false;

            ref var blob      = ref data.LaneGraphBlob.Value;
            var     pos2D     = new float2(worldPosition.x, worldPosition.z);
            float   minDistSq = float.MaxValue;

            for (int i = 0; i < blob.LaneBlobs.Length; i++)
            {
                ref var lane = ref blob.LaneBlobs[i];
                if (filter != LaneTags.None &&
                    (TrafficLaneGraphUtility.ByteToLaneTags(lane.LaneTags) & filter) == 0) continue;

                for (int p = 0; p < lane.LanePoints.Length; p++)
                {
                    float d = math.distancesq(pos2D,
                        new float2(lane.LanePoints[p].x, lane.LanePoints[p].z));
                    if (d >= minDistSq) continue;
                    minDistSq = d;
                    laneIndex = i;
                }
            }

            if (laneIndex < 0) return false;
            distanceMeters = math.sqrt(minDistSq);
            return true;
        }

        #endregion

        #region Internal Helpers

        private static bool TryGetSingleton(World world, out TrafficLaneGraphData data)
        {
            data  = default;
            var em    = world.EntityManager;
            var query = em.CreateEntityQuery(ComponentType.ReadOnly<TrafficLaneGraphData>());
            if (query.CalculateEntityCount() == 0) { query.Dispose(); return false; }
            data = query.GetSingleton<TrafficLaneGraphData>();
            query.Dispose();
            return true;
        }

        private static bool TryGetValidBlob(World world, int laneIndex, out TrafficLaneGraphData data)
        {
            data = default;
            if (!TryGetSingleton(world, out data)) return false;
            if (!data.IsInitialized || !data.LaneGraphBlob.IsCreated) return false;
            return (uint)laneIndex < (uint)data.LaneCount;
        }

        #endregion
    }
}