// Copyright © Blackbyte Games
// TrafficEngine - DOTS bridge for LaneGraph integration
// All rights reserved.

using System;
using System.Runtime.CompilerServices;
using LaneGraph;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
[assembly: InternalsVisibleTo("TrafficEngine.Vehicle")]
[assembly: InternalsVisibleTo("TrafficEngine.Crowd")]

namespace TrafficEngine
{
    /// <summary>
    ///     System responsible for maintaining the LaneGraph data in ECS as a singleton component.
    /// </summary>
    /// <remarks>
    ///     This system bridges the external LaneGraph tool with Unity's ECS architecture by:
    ///     1. **Initialization**: Converting LaneGraph data into ECS blob assets
    ///     2. **Runtime Updates**: Monitoring for lane state changes (traffic lights) and updating blob data
    ///     3. **Memory Management**: Properly disposing and recreating blob assets when needed
    ///     **Performance Considerations: **
    ///     - Runs in InitializationSystemGroup to ensure data is ready before simulation systems
    ///     - Uses periodic syncing (0.1 s intervals) to balance responsiveness with CPU overhead
    ///     - Change SyncInterval value if you only need to perform specific intervals based on
    ///     yellow-phase and green-phase duration setting in LaneStateController
    ///     - Blob assets provide zero-GC access for thousands of concurrent vehicle entities
    ///     - State change detection minimizes expensive blob reconstruction operations
    /// </remarks>
    [UpdateInGroup(typeof(TrafficEngineInitializationSystemGroup), OrderFirst = true)]
    internal partial class TrafficLaneGraphSingletonSystem : SystemBase
    {

        /// <summary>
        ///     Interval in seconds between synchronization checks with LaneGraphManager.
        /// </summary>
        /// <remarks>
        ///     Balance between responsiveness and performance:
        ///     - Lower values: More responsive to traffic light changes, higher CPU cost
        ///     - Higher values: Less responsive but better performance
        /// </remarks>
        private const float SyncInterval = 0.1f;

        /// <summary>
        ///     Flag to ensure immediate synchronization on the very first update.
        /// </summary>
        /// <remarks>
        ///     First, sync bypasses the time interval to ensure lane data is available
        ///     as quickly as possible for other systems that depend on it.
        /// </remarks>
        private bool _isFirstSync = true;

        /// <summary>
        ///     Entity containing the singleton TrafficLaneGraphData component.
        /// </summary>
        /// <remarks>
        ///     Created once during OnCreate and persists for the lifetime of the system.
        /// </remarks>
        private Entity _singletonEntity;

        /// <summary>
        ///     Accumulated time since the last synchronization with LaneGraphManager.
        /// </summary>
        /// <remarks>
        ///     Used to implement periodic syncing rather than checking every frame.
        ///     Reduces CPU overhead while maintaining reasonable responsiveness to state changes.
        /// </remarks>
        private float _timeSinceLastSync;

        /// <summary>
        ///     Initializes the system and creates the singleton entity with lane graph data.
        /// </summary>
        /// <remarks>
        ///     Creates the singleton entity that will hold lane graph data throughout the session.
        ///     Sets up system update requirements to ensure this system only runs when needed.
        ///     Initial data is marked as uninitialized until the first successful sync with LaneGraphManager.
        /// </remarks>
        protected override void OnCreate()
        {
            // Create a singleton entity to hold our lane graph data
            // This entity persists for the entire session and is accessed by other systems
            _singletonEntity = EntityManager.CreateEntity();
            EntityManager.AddComponentData(_singletonEntity,
                new TrafficLaneGraphData
                {
                    IsInitialized = false,
                    SceneBuildIndex = -1,
                    LaneCount = 0
                });
            
            #if UNITY_EDITOR
            EntityManager.SetName(_singletonEntity, "Traffic Lane Graph (Singleton)");
            #endif

            // Require this component for updates - system won't run if the component doesn't exist
            // Provides safety against edge cases where a singleton entity might be destroyed
            RequireForUpdate<TrafficLaneGraphData>();
        }

        /// <summary>
        ///     Main update loop that synchronizes ECS lane data with the external LaneGraphManager.
        /// </summary>
        protected override void OnUpdate()
        {
            // Accumulate time for periodic syncing
            _timeSinceLastSync += SystemAPI.Time.DeltaTime;

            // Only sync periodically to reduce CPU overhead, except for the very first sync
            if (!_isFirstSync && _timeSinceLastSync < SyncInterval)
                return;

            // Reset sync timer and first-sync flag
            _timeSinceLastSync = 0;
            _isFirstSync = false;

            // Check if the external LaneGraph system is available and initialized
            bool isLaneGraphInitialized = LaneGraphManager.IsInitialized;

            // Get the current state of our ECS lane data
            var currentData = EntityManager.GetComponentData<TrafficLaneGraphData>(_singletonEntity);

            // Handle case where LaneGraph becomes unavailable (scene change, etc.)
            if (!isLaneGraphInitialized)
            {
                // Only clean up if we previously had valid data
                if (currentData.IsInitialized)
                {
                    // Dispose blob asset to prevent memory leaks
                    if (currentData.LaneGraphBlob.IsCreated)
                    {
                        currentData.LaneGraphBlob.Dispose();
                    }
                    if (currentData.LaneGraphStateBlob.IsCreated)
                    {
                        currentData.LaneGraphStateBlob.Dispose();
                    }

                    // Mark data as invalid and reset counters
                    currentData.IsInitialized = false;
                    currentData.SceneBuildIndex = -1;
                    currentData.LaneCount = 0;
                    
                    // Reset blob references to default
                    currentData.LaneGraphBlob = default;
                    currentData.LaneGraphStateBlob = default;
                    
                    EntityManager.SetComponentData(_singletonEntity, currentData);
                    #if TRAFFIC_ENGINE_DEBUG && ENABLE_LANEGRAPH_DEBUGGING
                    Debug.Log("TrafficEngine: LaneGraph no longer initialized, updated ECS state");
                    #endif
                }
                return; // Exit early - nothing more to do without LaneGraphManager
            }

            // Get lane data from the external LaneGraph system
            var lanes = LaneGraphManager.Lanes;
            if (lanes == null)
            {
                #if TRAFFIC_ENGINE_DEBUG && ENABLE_LANEGRAPH_DEBUGGING
                Debug.LogWarning("TrafficEngine: LaneGraphManager.Lanes is null despite being initialized");
                #endif
                return; // Inconsistent state - abort this sync cycle
            }

            // Check if we need to create/recreate the blob data entirely.
            // This happens on the first load or when the scene is changed.
            if (!currentData.IsInitialized ||
                !currentData.LaneGraphBlob.IsCreated ||
                !currentData.LaneGraphStateBlob.IsCreated ||
                currentData.SceneBuildIndex != LaneGraphManager.SceneBuildIndex)
            {
                // Full blob creation/recreation needed - this is expensive but infrequent
                CreateLaneGraphDataBlob(ref currentData);
                EntityManager.SetComponentData(_singletonEntity, currentData);
                return; // Exit after full recreation
            }

            // We have valid blob data - check if only lane states have changed,
            // This is the common case for traffic light updates and is much less expensive
            CheckAndUpdateLaneStates(ref currentData, lanes);

            #if TRAFFIC_ENGINE_DEBUG && ENABLE_LANEGRAPH_DEBUGGING
            // Visualize curves for debugging
            VisualizeCurveRegions();
            #endif
        }

        /// <summary>
        ///     Checks for lane state changes and updates the blob if necessary.
        /// </summary>
        /// <param name="currentData">Current lane graph data to potentially update</param>
        /// <param name="lanes">Source lane data from LaneGraphManager</param>
        /// <remarks>
        ///     **Optimization Strategy: **
        ///     This method handles the common case where only traffic light states change
        ///     while all static lane data (geometry, connections, speeds) remains the same.
        /// </remarks>
        private void CheckAndUpdateLaneStates(ref TrafficLaneGraphData currentData, Lane[] lanes)
        {
            // Quick early-exit check before allocating NativeArray
            ref var blob = ref currentData.LaneGraphStateBlob.Value;
            bool anyStateChanged = false;
    
            // Quick scan without allocation first
            for (int i = 0; i < lanes.Length; i++)
            {
                if (blob.LaneStatesBlob[i] != (byte)lanes[i].CurrentLaneState)
                {
                    anyStateChanged = true;
                    break;
                }
            }
    
            // Early exit if no changes detected
            if (!anyStateChanged)
                return;

            // Only allocate if we know there are changes
            var laneStates = new NativeArray<byte>(lanes.Length, Allocator.TempJob);

            try
            {
                // Convert all lane states to byte representation
                for (int i = 0; i < lanes.Length; i++)
                {
                    laneStates[i] = (byte)lanes[i].CurrentLaneState;
                }

                // Create a new blob with updated states
                var newBlob = CreateLaneStateBlob(laneStates);

                // Atomically replace the old blob reference
                var oldBlob = currentData.LaneGraphStateBlob;
                currentData.LaneGraphStateBlob = newBlob;
                EntityManager.SetComponentData(_singletonEntity, currentData);

                // Clean up the old blob to prevent memory leaks
                if (oldBlob.IsCreated)
                {
                    oldBlob.Dispose();
                }

                #if TRAFFIC_ENGINE_DEBUG && ENABLE_LANEGRAPH_DEBUGGING
                Debug.Log($"TrafficEngine: Updated lane states for {lanes.Length} lanes");
                #endif
            }
            finally
            {
                // Always dispose of the temporary array, even if exceptions occur
                if (laneStates.IsCreated)
                {
                    laneStates.Dispose();
                }
            }
        }
        
        /// <summary>
        ///     Creates a new state blob containing only lane state data.
        /// </summary>
        /// <param name="laneStates">Updated lane states to include in the blob</param>
        /// <returns>New state blob asset with updated states</returns>
        private BlobAssetReference<TrafficLaneStateBlob> CreateLaneStateBlob(NativeArray<byte> laneStates)
        {
            var builder = new BlobBuilder(Allocator.Temp);

            try
            {
                ref var root = ref builder.ConstructRoot<TrafficLaneStateBlob>();

                // Allocate and populate the state array
                var stateArray = builder.Allocate(ref root.LaneStatesBlob, laneStates.Length);
                for (int i = 0; i < laneStates.Length; i++)
                {
                    stateArray[i] = laneStates[i];
                }

                return builder.CreateBlobAssetReference<TrafficLaneStateBlob>(Allocator.Persistent);
            }
            finally
            {
                builder.Dispose();
            }
        }

        /// <summary>
        ///     Creates a complete blob asset containing all lane data from LaneGraphManager.
        /// </summary>
        /// <param name="laneGraphData">Component data to populate with new blob reference</param>
        /// <remarks>
        ///     **When This Runs: **
        ///     - Initial system startup when no blob exists
        ///     - Lane count changes (adding/removing lanes - rare during runtime)
        ///     - LaneGraphManager reinitialization after scene changes
        /// </remarks>
        private void CreateLaneGraphDataBlob(ref TrafficLaneGraphData laneGraphData)
        {
            // Clean up any existing blob to prevent memory leaks
            if (laneGraphData.LaneGraphBlob.IsCreated)
            {
                laneGraphData.LaneGraphBlob.Dispose();
            }
            if (laneGraphData.LaneGraphStateBlob.IsCreated)
            {
                laneGraphData.LaneGraphStateBlob.Dispose();
            }

            var lanes = LaneGraphManager.Lanes;
            var laneComponents = LaneGraphManager.LaneComponents;

            try
            {
                // Create static data blob
                laneGraphData.LaneGraphBlob = CreateStaticLaneGraphBlob(lanes, laneComponents);
                
                // Create a dynamic state blob
                var laneStates = new NativeArray<byte>(lanes.Length, Allocator.TempJob);
                for (int i = 0; i < lanes.Length; i++)
                {
                    laneStates[i] = (byte)lanes[i].CurrentLaneState;
                }
                laneGraphData.LaneGraphStateBlob = CreateLaneStateBlob(laneStates);
                laneStates.Dispose();

                // Update component metadata
                laneGraphData.IsInitialized = true;
                laneGraphData.SceneBuildIndex = LaneGraphManager.SceneBuildIndex;
                laneGraphData.LaneCount = lanes.Length;

                #if TRAFFIC_ENGINE_DEBUG && ENABLE_LANEGRAPH_DEBUGGING
                Debug.Log($"TrafficEngine: Created lane graph blobs for {lanes.Length} lanes and {laneComponents.Length} boundaries");
                #endif
            }
            catch (Exception ex)
            {
                // Handle any errors during blob creation
                Debug.LogError($"TrafficEngine: Failed to create lane data blob: {ex.Message}");
                
                // Clean up any partially created blobs
                if (laneGraphData.LaneGraphBlob.IsCreated)
                {
                    laneGraphData.LaneGraphBlob.Dispose();
                    laneGraphData.LaneGraphBlob = default;
                }
                if (laneGraphData.LaneGraphStateBlob.IsCreated)
                {
                    laneGraphData.LaneGraphStateBlob.Dispose();
                    laneGraphData.LaneGraphStateBlob = default;
                }
                laneGraphData.IsInitialized = false;
                laneGraphData.LaneCount = 0;
                throw; // Re-throw to prevent the system from continuing with an invalid state
            }
        }
        
        /// <summary>
        ///     Creates the static lane graph blob containing geometry, connections, and boundary data.
        /// </summary>
        /// <param name="lanes">Source lane data from LaneGraphManager</param>
        /// <param name="laneComponents">Source boundary component data from LaneGraphManager</param>
        /// <returns>Static blob asset reference</returns>
        private BlobAssetReference<TrafficLaneGraphBlob> CreateStaticLaneGraphBlob(Lane[] lanes, LaneComponentData[] laneComponents)
        {
            var builder = new BlobBuilder(Allocator.Temp);
            var laneToBoundaryMap = new NativeHashMap<int, int>(lanes.Length, Allocator.Temp);
            try
            {
                ref var root = ref builder.ConstructRoot<TrafficLaneGraphBlob>();

                // Allocate arrays for lanes and boundaries
                int laneCount = lanes.Length;
                var trafficLaneBlobs = builder.Allocate(ref root.LaneBlobs, laneCount);
                var laneBoundaryBlobs = builder.Allocate(ref root.LaneBoundaryBlobs, laneComponents.Length);

                // STEP 1: Process boundary components first and create lane-to-boundary mapping
                for (int boundaryIndex = 0; boundaryIndex < laneComponents.Length; boundaryIndex++)
                {
                    var component = laneComponents[boundaryIndex];

                    // Process lane indexes for this boundary
                    if (component.LanesIndex is { Length: > 0 })
                    {
                        var lanesIndexBuilder = builder.Allocate(ref laneBoundaryBlobs[boundaryIndex].LanesIndexes, component.LanesIndex.Length);
                        for (int j = 0; j < component.LanesIndex.Length; j++)
                        {
                            int laneIndex = component.LanesIndex[j];
                            lanesIndexBuilder[j] = laneIndex;

                            // Create mapping from lane to boundary
                            laneToBoundaryMap.TryAdd(laneIndex, boundaryIndex);
                        }
                    }
                    else
                    {
                        builder.Allocate(ref laneBoundaryBlobs[boundaryIndex].LanesIndexes, 0);
                    }

                    // Process boundary points
                    if (component.BoundaryPoints is { Length: > 0 })
                    {
                        var boundaryPointsBuilder = builder.Allocate(ref laneBoundaryBlobs[boundaryIndex].BoundaryPoints, component.BoundaryPoints.Length);
                        for (int j = 0; j < component.BoundaryPoints.Length; j++)
                        {
                            boundaryPointsBuilder[j] = component.BoundaryPoints[j];
                        }
                    }
                    else
                    {
                        builder.Allocate(ref laneBoundaryBlobs[boundaryIndex].BoundaryPoints, 0);
                        #if TRAFFIC_ENGINE_DEBUG && ENABLE_LANEGRAPH_DEBUGGING
                        Debug.LogWarning($"TrafficEngine: Lane component {component.ComponentId} has no boundary points");
                        #endif
                    }
                }

                // STEP 2: Process lanes and assign boundary IDs
                for (int i = 0; i < laneCount; i++)
                {
                    var lane = lanes[i];

                    // Copy basic lane properties (frequently accessed data)
                    trafficLaneBlobs[i].LaneIndex = lane.LaneIndex;
                    trafficLaneBlobs[i].LaneSpeed = lane.LaneConfiguration.Speed;
                    trafficLaneBlobs[i].LaneWidth = lane.LaneConfiguration.Width;
                    trafficLaneBlobs[i].LaneDirection = (byte)lane.LaneConfiguration.Direction;
                    trafficLaneBlobs[i].LaneTags = (byte)lane.LaneConfiguration.Tags;
                    trafficLaneBlobs[i].IsIntersectionLane = lane.IsIntersectionLane;

                    // Assign boundary blob ID
                    if (laneToBoundaryMap.TryGetValue(lane.LaneIndex, out int boundaryId))
                    {
                        trafficLaneBlobs[i].LaneBoundaryBlobId = boundaryId;
                    }
                    else
                    {
                        trafficLaneBlobs[i].LaneBoundaryBlobId = -1; // No boundary assigned
                        #if TRAFFIC_ENGINE_DEBUG && ENABLE_LANEGRAPH_DEBUGGING
                        Debug.LogWarning($"TrafficEngine: Lane {lane.LaneIndex} has no associated boundary component");
                        #endif
                    }

                    // Process lane geometry (points defining the lane path)
                    if (lane.LanePoints is { Length: > 0 })
                    {
                        ProcessLaneGeometry(ref builder, ref trafficLaneBlobs[i], lane.LanePoints);
                    }
                    else
                    {
                        CreateEmptyLaneGeometry(ref builder, ref trafficLaneBlobs[i]);
                        #if TRAFFIC_ENGINE_DEBUG && ENABLE_LANEGRAPH_DEBUGGING
                        Debug.LogWarning($"TrafficEngine: Lane {lane.LaneIndex} has no points");
                        #endif
                    }

                    // Process lane connections - links to other lanes for pathfinding
                    if (lane.LaneLinkers is { Length: > 0 })
                    {
                        ProcessLaneConnections(ref builder, ref trafficLaneBlobs[i], lane.LaneLinkers);
                    }
                    else
                    {
                        CreateEmptyConnections(ref builder, ref trafficLaneBlobs[i]);
                    }
                }

                // Create and return a final blob
                return builder.CreateBlobAssetReference<TrafficLaneGraphBlob>(Allocator.Persistent);
            }
            finally
            {
                builder.Dispose();
                laneToBoundaryMap.Dispose();
            }
        }

        /// <summary>
        ///     Processes lane geometry data and pre-computes cumulative distances for performance.
        /// </summary>
        /// <param name="builder">Blob builder for creating nested arrays</param>
        /// <param name="laneBlob">Lane blob being constructed</param>
        /// <param name="lanePoints">Source points from LaneGraphManager</param>
        private void ProcessLaneGeometry(ref BlobBuilder builder, ref TrafficLaneBlob laneBlob, float3[] lanePoints)
        {
            int pointCount = lanePoints.Length;

            // Allocate arrays for points and cumulative distances
            var pointsBuilder = builder.Allocate(ref laneBlob.LanePoints, pointCount);
            var distanceBuilder = builder.Allocate(ref laneBlob.CumulativeLaneDistances, pointCount);
            float[] distances = new float[pointCount];

            // Copy points and compute cumulative distances in a single pass
            float cumulativeDistance = 0;
            for (int j = 0; j < pointCount; j++)
            {
                // Copy the 3D point
                pointsBuilder[j] = lanePoints[j];

                // Compute cumulative distance from lane start
                if (j == 0)
                {
                    distanceBuilder[j] = 0; // The First point is at distance 0
                }
                else
                {
                    // Add distance from the previous point
                    cumulativeDistance += math.distance(lanePoints[j], lanePoints[j - 1]);
                    distanceBuilder[j] = cumulativeDistance;
                }
                distances[j] = cumulativeDistance;
            }

            // Store total length for quick access
            laneBlob.TotalLength = cumulativeDistance;

            // Analyze and create curve regions
            var curveRegions = AnalyzeCurveRegions(lanePoints, distances);
            try
            {
                var curveBuilder = builder.Allocate(ref laneBlob.CurveRegions, curveRegions.Length);
                for (int i = 0; i < curveRegions.Length; i++)
                {
                    curveBuilder[i] = curveRegions[i];
                }
            }
            finally
            {
                curveRegions.Dispose();
            }

            #if TRAFFIC_ENGINE_DEBUG  && ENABLE_LANEGRAPH_DEBUGGING
            // Debug the first few lanes in detail
            DebugLaneGeometry(lanePoints, distances, laneBlob.LaneIndex);
            #endif
        }

        /// <summary>
        ///     Processes lane connection data for pathfinding and navigation.
        /// </summary>
        /// <param name="builder">Blob builder for creating connection arrays</param>
        /// <param name="laneBlob">Lane blob being constructed</param>
        /// <param name="laneLinkers">Source connections from LaneGraphManager</param>
        /// <remarks>
        ///     Converts LaneGraph connection data to ECS format:
        ///     - Preserves connection types for pathfinding algorithms
        ///     - Uses direct array indices for O(1) lane lookup
        ///     - Maintains all connection metadata needed for navigation decisions
        /// </remarks>
        private void ProcessLaneConnections(ref BlobBuilder builder, ref TrafficLaneBlob laneBlob, LaneLinker[] laneLinkers)
        {
            var connectionsBuilder = builder.Allocate(ref laneBlob.Connections, laneLinkers.Length);

            for (int j = 0; j < laneLinkers.Length; j++)
            {
                connectionsBuilder[j] = new LaneConnection
                {
                    TargetLaneIndex = laneLinkers[j].LaneIndex,
                    LinkType = (byte)laneLinkers[j].LinkType
                };
            }
        }

        /// <summary>
        ///     Creates empty geometry arrays for lanes without valid points.
        /// </summary>
        /// <param name="builder">Blob builder for creating arrays</param>
        /// <param name="laneBlob">Lane blob being constructed</param>
        /// <remarks>
        ///     Handles the edge case where LaneGraphManager provides lanes without geometry.
        ///     Creates zero-length arrays to maintain data structure consistency.
        /// </remarks>
        private void CreateEmptyLaneGeometry(ref BlobBuilder builder, ref TrafficLaneBlob laneBlob)
        {
            builder.Allocate(ref laneBlob.LanePoints, 0);
            builder.Allocate(ref laneBlob.CumulativeLaneDistances, 0);
            builder.Allocate(ref laneBlob.CurveRegions, 0);
            laneBlob.TotalLength = 0;
        }

        /// <summary>
        ///     Creates the empty connection array for terminal lanes.
        /// </summary>
        /// <param name="builder">Blob builder for creating arrays</param>
        /// <param name="laneBlob">Lane blob being constructed</param>
        /// <remarks>
        ///     Terminal lanes (dead ends) have no outgoing connections but still need
        ///     a valid empty array to maintain data structure consistency.
        /// </remarks>
        private void CreateEmptyConnections(ref BlobBuilder builder, ref TrafficLaneBlob laneBlob)
        {
            builder.Allocate(ref laneBlob.Connections, 0);
        }

        /// <summary>
        ///     Cleans up resources when the system is destroyed.
        /// </summary>
        protected override void OnDestroy()
        {
            // Clean up a blob asset if it exists
            if (!EntityManager.Exists(_singletonEntity))
                return;

            var data = EntityManager.GetComponentData<TrafficLaneGraphData>(_singletonEntity);
            if (data.LaneGraphBlob.IsCreated)
            {
                data.LaneGraphBlob.Dispose();
            }
            if (data.LaneGraphStateBlob.IsCreated)
            {
                data.LaneGraphStateBlob.Dispose();
            }
            EntityManager.DestroyEntity(_singletonEntity);
        }

        #region Curve Analysis

        /// <summary>
        ///     Processes the curve regions in a lane
        /// </summary>
        /// <param name="points">The waypoints in a lane.</param>
        /// <param name="distances">The cumulative distances to waypoints.</param>
        /// <returns>List of curve regions for the lane.</returns>
        private NativeList<CurveRegion> AnalyzeCurveRegions(float3[] points, float[] distances)
        {
            var regions = new NativeList<CurveRegion>(Allocator.Temp);

            if (points.Length < 4) return regions;

            const float forwardThreshold = 0.999f;
            const float minCurveLength = 5f;

            bool inCurve = false;
            int curveStartIndex = 0;
            float curveStartDistance = 0;

            for (int i = 1; i < points.Length - 1; i++)
            {
                var prevDirection = math.normalize(points[i] - points[i - 1]);
                var nextDirection = math.normalize(points[i + 1] - points[i]);

                float dot = math.dot(prevDirection, nextDirection);
                bool isForward = dot > forwardThreshold;

                if (!inCurve && !isForward)
                {
                    inCurve = true;
                    curveStartIndex = i;
                    curveStartDistance = distances[i];

                }
                else if (inCurve && isForward)
                {
                    float curveEndDistance = distances[i];
                    float curveLength = curveEndDistance - curveStartDistance;

                    if (curveLength >= minCurveLength)
                    {
                        AnalyzeCurveSegment(regions, points, curveStartIndex, i,
                            curveStartDistance, curveEndDistance);
                    }

                    inCurve = false;
                }
            }

            // Handle curve extending to end
            if (inCurve)
            {
                float curveEndDistance = distances[^1];
                float curveLength = curveEndDistance - curveStartDistance;

                if (curveLength >= minCurveLength)
                {
                    AnalyzeCurveSegment(regions, points, curveStartIndex, points.Length - 1,
                        curveStartDistance, curveEndDistance);
                }
            }

            return regions;
        }

        /// <summary>
        ///     Analyzes a curve segment and creates a CurveRegion definition with calculated properties.
        /// </summary>
        /// <param name="regions">List to store the created curve region definitions</param>
        /// <param name="points">Array of 3D points defining the lane geometry</param>
        /// <param name="startIndex">Index of the first point in the curve segment</param>
        /// <param name="endIndex">Index of the last point in the curve segment</param>
        /// <param name="startDistance">Cumulative distance to the start of the curve</param>
        /// <param name="endDistance">Cumulative distance to the end of the curve</param>
        /// <remarks>
        ///     **Implementation Details**
        ///     - Uses 3-point sampling to calculate curve radius
        ///     - Adapts sampling spacing based on curve length
        ///     - Falls back to geometric calculation for extreme radius values
        ///     - Classifies curves and calculates safe speeds based on physics
        ///     **Safety Considerations**
        ///     - Enforces minimum/maximum radius bounds
        ///     - Applies safety factors to speed calculations
        ///     - Handles edge cases for very short curves
        /// </remarks>
        private void AnalyzeCurveSegment(NativeList<CurveRegion> regions, float3[] points,
            int startIndex, int endIndex, float startDistance, float endDistance)
        {
            int curvePointCount = endIndex - startIndex + 1;
            if (curvePointCount < 3) return;

            int spacing = 3; // Use 3-point spacing
            if (curvePointCount >= 6)
            {
                spacing = math.max(3, curvePointCount / 4); // Wider spacing for longer curves
            }

            var p1 = points[startIndex];
            float3 p2, p3;

            if (startIndex + spacing < endIndex && startIndex + spacing * 2 <= endIndex)
            {
                p2 = points[startIndex + spacing];
                p3 = points[startIndex + spacing * 2];
            }
            else
            {
                // Fallback for shorter curves
                p2 = points[(startIndex + endIndex) / 2];
                p3 = points[endIndex];
            }

            float radius = Calculate3PointRadius(p1, p2, p3);

            if (radius is < 10f or > 500f)
            {
                // Geometric fallback
                var startDir = math.normalize(points[math.min(startIndex + 2, endIndex)] - points[startIndex]);
                var endDir = math.normalize(points[endIndex] - points[math.max(endIndex - 2, startIndex)]);
                float totalAngle = math.acos(math.clamp(math.dot(startDir, endDir), -1f, 1f));

                if (totalAngle > 0.01f)
                {
                    float arcLength = endDistance - startDistance;
                    radius = arcLength / totalAngle;
                }
            }

            radius = math.clamp(radius, 10f, 500f);

            // Classification based on your actual data ranges
            var curveType = ClassifyCurveType(radius);
            float recommendedSpeed = CalculateRealisticSpeed(radius, curveType);
            float severity = CalculateSeverityByRadius(radius);
            byte turnDirection = CalculateTurnDirection(points, startIndex, endIndex);

            regions.Add(new CurveRegion
            {
                StartDistance = startDistance,
                EndDistance = endDistance,
                RecommendedSpeed = recommendedSpeed,
                CurveType = curveType,
                Severity = severity,
                TurnDirection = turnDirection
            });
        }

        /// <summary>
        ///     Calculates the turn direction of a curve based on a series of points.
        /// </summary>
        /// <remarks>
        ///     Determines whether a given curve, defined by a sequence of points, turns left, right, or remains straight.
        ///     Uses the cross-product of directional vectors to compute the turn between the start, midpoint, and end of the
        ///     curve.
        /// </remarks>
        /// <param name="points">An array of points representing the curve.</param>
        /// <param name="startIndex">The index of the starting point in the curve.</param>
        /// <param name="endIndex">The index of the ending point in the curve.</param>
        /// <returns>
        ///     A byte value representing the direction:
        ///     0 for straight, 1 for the left, and 2 for right.
        /// </returns>
        private byte CalculateTurnDirection(float3[] points, int startIndex, int endIndex)
        {
            if (endIndex - startIndex < 2) return 0;

            // Use start, middle, and end points of the curve
            var startPoint = points[startIndex];
            var midPoint = points[(startIndex + endIndex) / 2];
            var endPoint = points[endIndex];

            // Calculate the turn direction using cross-product
            var dir1 = math.normalize(midPoint - startPoint);
            var dir2 = math.normalize(endPoint - midPoint);
            var cross = math.cross(dir1, dir2);

            // Return direction: 1 = left, 2 = right, 0 = straight
            return cross.y > 0.15f ? (byte)2 : cross.y < -0.15f ? (byte)1 : (byte)0;
        }

        /// <summary>
        ///     Classifies the curve type based on the provided radius.
        /// </summary>
        /// <param name="radius">The radius of the curve to classify in meters.</param>
        /// <returns>A <see cref="CurveType" /> indicating the type of curve such as Hairpin, Sharp, Moderate, or Gentle.</returns>
        private CurveType ClassifyCurveType(float radius)
        {
            return radius switch
            {
                < 10f => CurveType.Hairpin,
                < 12f => CurveType.Sharp,
                < 16f => CurveType.Moderate,
                _ => CurveType.Gentle
            };
        }

        /// <summary>
        ///     Calculates a realistic speed for a vehicle based on the radius of a curve and the type of the curve.
        /// </summary>
        /// <remarks>
        ///     This method uses physical principles such as gravity and friction, along with safety factors and
        ///     specific curve type modifiers, to determine an appropriate speed that balances safety and performance.
        ///     A minimum speed is enforced regardless of the calculated value.
        /// </remarks>
        /// <param name="radius">The radius of the curve, in meters, which determines the curve's sharpness.</param>
        /// <param name="curveType">The type of the curve, represented as an enumeration, which alters the speed calculation.</param>
        /// <returns>Returns the calculated speed in meters per second as a realistic value for the given curve parameters.</returns>
        private float CalculateRealisticSpeed(float radius, CurveType curveType)
        {
            const float gravity = 9.81f;
            const float friction = 0.7f;
            const float safetyFactor = 0.8f;

            float maxSpeed = math.sqrt(friction * gravity * radius);

            float typeModifier = curveType switch
            {
                CurveType.Gentle => 0.98f,
                CurveType.Moderate => 0.93f,
                CurveType.Sharp => 0.88f,
                CurveType.Hairpin => 0.7f,
                _ => 1.0f
            };

            return math.max(5f, maxSpeed * safetyFactor * typeModifier); // Higher minimum speed
        }

        /// <summary>
        ///     Calculates the radius of a circle defined by three points in 3D space.
        /// </summary>
        /// <param name="p1">The first point.</param>
        /// <param name="p2">The second point.</param>
        /// <param name="p3">The third point.</param>
        /// <returns>
        ///     The radius of the circle formed by the three points.
        ///     Returns a large default value if the points are nearly collinear or distances are very small.
        /// </returns>
        private float Calculate3PointRadius(float3 p1, float3 p2, float3 p3)
        {
            float a = math.distance(p1, p2);
            float b = math.distance(p2, p3);
            float c = math.distance(p1, p3);

            if (a < 0.01f || b < 0.01f || c < 0.01f) return 1000f;

            float s = (a + b + c) / 2f;
            float area = math.sqrt(math.max(0f, s * (s - a) * (s - b) * (s - c)));

            if (area < 0.001f) return 1000f;

            return a * b * c / (4f * area);
        }

        /// <summary>
        ///     Calculates the severity of a curve based on its radius.
        /// </summary>
        /// <param name="radius">The radius of the curve, where larger values correspond to less sharp curves.</param>
        /// <returns>
        ///     A float value representing the severity level of the curve. The severity increases as the radius decreases,
        ///     indicating a sharper curve.
        /// </returns>
        private float CalculateSeverityByRadius(float radius)
        {
            return radius switch
            {
                > 400f => 0.1f,
                > 200f => math.lerp(0.1f, 0.4f, (400f - radius) / 200f),
                > 100f => math.lerp(0.4f, 0.7f, (200f - radius) / 100f),
                > 50f => math.lerp(0.7f, 0.9f, (100f - radius) / 50f),
                _ => 1.0f
            };
        }

        #endregion

        #if TRAFFIC_ENGINE_DEBUG && ENABLE_LANEGRAPH_DEBUGGING

        /// <summary>
        ///     Visualizes detected curve regions for debugging purposes.
        /// </summary>
        private void VisualizeCurveRegions()
        {
            if (!EntityManager.Exists(_singletonEntity))
                return;

            var data = EntityManager.GetComponentData<TrafficLaneGraphData>(_singletonEntity);
            if (!data.IsInitialized || !data.LaneGraphBlob.IsCreated)
                return;

            ref var blob = ref data.LaneGraphBlob.Value;

            for (int laneIndex = 0; laneIndex < blob.LaneBlobs.Length; laneIndex++)
            {
                ref var laneBlob = ref blob.LaneBlobs[laneIndex];
                ref var curveRegions = ref laneBlob.CurveRegions;
                ref var lanePoints = ref laneBlob.LanePoints;
                ref var distances = ref laneBlob.CumulativeLaneDistances;

                if (lanePoints.Length < 2) continue;

                // Draw lane centerline in white
                for (int i = 0; i < lanePoints.Length - 1; i++)
                {
                    Debug.DrawLine(lanePoints[i], lanePoints[i + 1], Color.white, SyncInterval);
                }

                // Draw curve regions with color coding
                for (int i = 0; i < curveRegions.Length; i++)
                {
                    var curve = curveRegions[i];

                    // Get color based on the curve type
                    var curveColor = GetCurveTypeColor(curve.CurveType);

                    // Find start and end positions on the lane
                    var startPos = GetPositionAtDistance(ref lanePoints, ref distances, curve.StartDistance);
                    var endPos = GetPositionAtDistance(ref lanePoints, ref distances, curve.EndDistance);

                    // Draw the curve region as a thick-colored line
                    Debug.DrawLine(startPos, endPos, curveColor, SyncInterval);

                    // Draw markers at start and end
                    Debug.DrawRay(startPos, math.up() * 2f, curveColor, SyncInterval);
                    Debug.DrawRay(endPos, math.up() * 2f, curveColor, SyncInterval);
                }
            }
        }

        private Color GetCurveTypeColor(CurveType curveType)
        {
            return curveType switch
            {
                CurveType.Gentle => Color.green,
                CurveType.Moderate => Color.yellow,
                CurveType.Sharp => Color.red,
                CurveType.Hairpin => Color.magenta,
                _ => Color.gray
            };
        }

        private float3 GetPositionAtDistance(ref BlobArray<float3> points, ref BlobArray<float> distances, float targetDistance)
        {
            if (points.Length == 0) return float3.zero;
            if (targetDistance <= 0) return points[0];
            if (targetDistance >= distances[^1]) return points[^1];

            // Find the segment containing the target distance
            for (int i = 0; i < distances.Length - 1; i++)
            {
                if (distances[i] <= targetDistance && targetDistance <= distances[i + 1])
                {
                    // Interpolate between points
                    float segmentLength = distances[i + 1] - distances[i];
                    if (segmentLength < 0.001f) return points[i];

                    float t = (targetDistance - distances[i]) / segmentLength;
                    return math.lerp(points[i], points[i + 1], t);
                }
            }

            return points[^1];
        }

        // ReSharper disable once UnusedMember.Local
        private void DebugLaneGeometry(float3[] points, float[] distances, int laneIndex)
        {
            Debug.Log($"=== LANE {laneIndex} ANALYSIS ===");
            Debug.Log($"Total points: {points.Length}, Total length: {distances[^1]:F1}m");

            // Log the first few points with exact positions and distances
            Debug.Log("First 10 points:");
            for (int i = 0; i < math.min(10, points.Length); i++)
            {
                float stepDistance = i > 0 ? distances[i] - distances[i - 1] : 0f;
                Debug.Log($"Point {i}: pos=({points[i].x:F2}, {points[i].y:F2}, {points[i].z:F2}), " +
                          $"cumDist={distances[i]:F2}m, step={stepDistance:F2}m");
            }

            // Log middle section
            if (points.Length > 20)
            {
                int mid = points.Length / 2;
                Debug.Log($"Middle section around point {mid}:");
                for (int i = math.max(0, mid - 2); i < math.min(points.Length, mid + 3); i++)
                {
                    float stepDistance = i > 0 ? distances[i] - distances[i - 1] : 0f;
                    Debug.Log($"Point {i}: pos=({points[i].x:F2}, {points[i].y:F2}, {points[i].z:F2}), " +
                              $"cumDist={distances[i]:F2}m, step={stepDistance:F2}m");
                }
            }

            // Log last few points
            Debug.Log("Last 5 points:");
            for (int i = math.max(0, points.Length - 5); i < points.Length; i++)
            {
                float stepDistance = i > 0 ? distances[i] - distances[i - 1] : 0f;
                Debug.Log($"Point {i}: pos=({points[i].x:F2}, {points[i].y:F2}, {points[i].z:F2}), " +
                          $"cumDist={distances[i]:F2}m, step={stepDistance:F2}m");
            }

            // Analyze direction changes across the entire lane
            Debug.Log("Direction change analysis:");
            for (int i = 1; i < points.Length - 1; i++)
            {
                var prevDir = math.normalize(points[i] - points[i - 1]);
                var nextDir = math.normalize(points[i + 1] - points[i]);
                float dot = math.dot(prevDir, nextDir);
                float angle = math.acos(math.clamp(dot, -1f, 1f)) * 57.2958f; // Convert to degrees

                if (angle > 1f) // Only log significant direction changes
                {
                    Debug.Log($"Point {i} (dist={distances[i]:F1}m): direction change = {angle:F1}°, dot = {dot:F3}");
                }
            }

            // Calculate what the radius SHOULD be visually
            var startPoint = points[0];
            var endPoint = points[^1];
            var midPoint = points[points.Length / 2];

            float visualRadius = Calculate3PointRadius(startPoint, midPoint, endPoint);
            Debug.Log($"Visual radius (start-mid-end): {visualRadius:F1}m");

            // Try different spacing for radius calculation
            if (points.Length > 10)
            {
                for (int spacing = 3; spacing <= math.min(10, points.Length / 3); spacing++)
                {
                    var p1 = points[0];
                    var p2 = points[spacing];
                    var p3 = points[spacing * 2];

                    if (spacing * 2 < points.Length)
                    {
                        float spacedRadius = Calculate3PointRadius(p1, p2, p3);
                        Debug.Log($"Radius with {spacing}-point spacing: {spacedRadius:F1}m");
                    }
                }
            }

            Debug.Log($"=== END LANE {laneIndex} ===\n");
        }
        #endif
    }
}