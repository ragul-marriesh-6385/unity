// Copyright © Blackbyte Games
// TrafficEngine - DOTS bridge for LaneGraph integration
// All rights reserved.

using System;
using Unity.Entities;
using Unity.Mathematics;

namespace TrafficEngine
{
    #region Component Data
    
    /// <summary>
    ///     Singleton component containing the complete lane graph data for traffic simulation.
    /// </summary>
    /// <remarks>
    ///     This component bridges the LaneGraph external tool with Unity's ECS architecture.
    ///     It maintains a blob asset reference for high-performance read-only access across
    ///     thousands of lanes while supporting runtime state updates for traffic signals.
    /// </remarks>
    [Serializable]
    public struct TrafficLaneGraphData : IComponentData
    {
        /// <summary>
        ///     Indicates whether the lane graph data has been successfully loaded and is ready for use.
        /// </summary>
        /// <remarks>
        ///     Systems should check this flag before attempting to access LaneGraphBlob.
        ///     Set to false during initialization or when LaneGraphManager becomes unavailable.
        /// </remarks>
        public bool IsInitialized;
        
        /// <summary>
        /// Gets the scene build index for current LaneGraphData.
        /// </summary>
        public int SceneBuildIndex;

        /// <summary>
        ///     Blob asset reference containing all lane graph data optimized for high-performance access.
        /// </summary>
        /// <remarks>
        ///     This blob is reconstructed whenever:
        ///     - Initial lane graph loading occurs
        ///     - Lane states change (traffic lights signal, etc.)
        /// </remarks>
        public BlobAssetReference<TrafficLaneGraphBlob> LaneGraphBlob;

        /// <summary>
        ///     Represents a blob asset reference containing the state data for all traffic lanes in a scene.
        /// </summary>
        /// <remarks>
        ///     Provides high-performance, read-only access to the runtime state of lanes,
        ///     such as current traffic signal states.
        /// </remarks>
        public BlobAssetReference<TrafficLaneStateBlob> LaneGraphStateBlob;
        
        /// <summary>
        ///     Total number of lanes in the traffic system.
        /// </summary>
        /// <remarks>
        ///     Cached for quick access without dereferencing the blob.
        ///     Used for validation and memory allocation sizing.
        /// </remarks>
        public int LaneCount;
    }

    #endregion

    #region Structs Data
    
    /// <summary>
    ///     Root blob structure containing all lane graph data organized for optimal memory access patterns.
    /// </summary>
    /// <remarks>
    ///     Design philosophy: Separates frequently changing data (lane states) from static data
    ///     to minimize blob reconstruction overhead. Lane states change every traffic light cycle,
    ///     while static lane properties never change during runtime unless overridden by the user.
    /// </remarks>
    public struct TrafficLaneGraphBlob
    {
        /// <summary>
        ///     Array of static lane data that never changes during runtime.
        /// </summary>
        /// <remarks>
        ///     Contains lane geometry, speed limits, physical properties, and connections.
        ///     Each element contains nested blob arrays for variable-length data (points, connections).
        /// </remarks>
        public BlobArray<TrafficLaneBlob> LaneBlobs;

        /// <summary>
        ///     Blob asset reference containing lane boundary data for crowd navigation
        /// </summary>
        public BlobArray<TrafficLaneBoundaryBlob> LaneBoundaryBlobs;
    }

    /// <summary>
    ///     Blob struct representing the dynamic state of traffic lanes in the simulation.
    /// </summary>
    /// <remarks>
    ///     This struct contains runtime-updated lane states separated from static data to
    ///     optimize performance and memory usage.
    ///     It facilitates frequent updates, such as changes in traffic light cycles,
    ///     while avoiding unnecessary reconstruction of
    ///     static lane information.
    /// </remarks>
    public struct TrafficLaneStateBlob
    {
        /// <summary>
        ///     Separate array of lane states for efficient runtime updates.
        /// </summary>
        /// <remarks>
        ///     Kept separate from static data because:
        ///     - Lane states change frequently (every traffic light cycle)
        ///     - Updating only states avoids reconstructing large static data blobs
        ///     - Minimal memory footprint (one byte per lane)
        /// </remarks>
        public BlobArray<byte> LaneStatesBlob;
    }

    /// <summary>
    ///     Complete static data for a single lane in the traffic system.
    /// </summary>
    /// <remarks>
    ///     Designed as Array-of-Structures (AoS) for optimal cache performance when processing
    ///     individual lanes through IJobEntity patterns.
    /// </remarks>
    public struct TrafficLaneBlob
    {
        /// <summary>
        ///     Original lane index from the LaneGraph system for external reference.
        ///     IMPORTANT NOTE : When populated in blob array of TrafficLaneBlob,
        ///     index in the array is same as LaneIndex.
        /// </summary>
        public int LaneIndex;

        /// <summary>
        ///     Speed limit for this lane in meters per second.
        /// </summary>
        /// <remarks>
        ///     Used by vehicle movement systems to determine target speeds.
        ///     Frequently accessed during vehicle spawning and movement speed calculations.
        /// </remarks>
        public float LaneSpeed;

        /// <summary>
        ///     Physical width of the lane in meters.
        /// </summary>
        /// <remarks>
        ///     Used for:
        ///     - Vehicle spawning collision detection
        ///     - Lane-changing calculations
        /// </remarks>
        public float LaneWidth;

        /// <summary>
        ///     Traffic flow direction encoded as byte for memory efficiency.
        /// </summary>
        /// <remarks>
        ///     Stored as byte instead of enum to minimize memory usage in blob arrays.
        ///     Use TrafficLaneGraphUtility.ByteToLaneDirection() for conversion.
        ///     Critical for vehicle pathfinding and movement validation.
        /// </remarks>
        public byte LaneDirection;

        /// <summary>
        ///     Lane classification tags encoded as byte flags.
        /// </summary>
        /// <remarks>
        ///     Determines which vehicle types can use this lane (vehicles, pedestrians, etc.).
        ///     Frequently accessed during vehicle spawning compatibility checks.
        ///     Use TrafficLaneGraphUtility.ByteToLaneTags() for conversion.
        /// </remarks>
        public byte LaneTags;

        /// <summary>
        ///     Sequence of 3D points defining the lane's geometric path.
        /// </summary>
        /// <remarks>
        ///     Variable-length array containing the lane's centerline path.
        ///     Used for:
        ///     - Vehicle positioning and movement along lanes
        ///     - Distance calculations and interpolation
        ///     - Lane transition planning
        ///     Points are ordered from lane start to end,
        ///     typically spaced apart depending on lane curvature complexity.
        /// </remarks>
        public BlobArray<float3> LanePoints;

        /// <summary>
        ///     Cumulative distances from lane start to each point for fast distance queries.
        /// </summary>
        /// <remarks>
        ///     Pre-computed during blob creation to avoid runtime distance calculations.
        ///     Critical performance optimization: enables O(1) distance-to-point lookups
        ///     instead of O(n) traversal during vehicle positioning updates.
        ///     Array length matches LanePoints. Element [i] contains the total distance
        ///     from lane start to point [i]. Used extensively by movement systems.
        /// </remarks>
        public BlobArray<float> CumulativeLaneDistances;

        /// <summary>
        ///     Total length of the lane in meters for quick reference.
        /// </summary>
        /// <remarks>
        ///     Cached value equal to CumulativeLaneDistances[^1] to avoid array access
        ///     when only the total length is needed. Used for:
        ///     - Vehicle spawning distribution
        ///     - Lane capacity calculations
        ///     - Progress percentage calculations
        /// </remarks>
        public float TotalLength;

        /// <summary>
        ///     Connections to other lanes for pathfinding and navigation.
        /// </summary>
        /// <remarks>
        ///     Variable-length array of lane connections (incoming/outgoing).
        ///     Used by navigation systems to determine valid lane transitions.
        ///     Connection types include:
        ///     - Straight continuation-lanes -
        ///     Left/right turn lanes
        ///     - Merge/split connections
        ///     - U-turn possibilities
        ///     Empty array for terminal lanes (dead ends).
        /// </remarks>
        public BlobArray<LaneConnection> Connections;

        /// <summary>
        ///     Essential factors required for curve analysis system implementation.
        /// </summary>
        public BlobArray<CurveRegion> CurveRegions;

        /// <summary>
        /// Specifies whether the lane represents an intersection within the traffic lane graph.
        /// </summary>
        /// <remarks>
        /// This flag is used to identify lanes that form part of an intersection,
        /// enabling the spawn system to avoid spawning on intersections and other logic.
        /// </remarks>
        public bool IsIntersectionLane;

        /// <summary>
        /// Unique ID for the lane boundary blob.
        /// </summary>
        public int LaneBoundaryBlobId;
    }

    /// <summary>
    /// Blob structure containing lane boundary data for crowd navigation
    /// </summary>
    public struct TrafficLaneBoundaryBlob
    {
        /// <summary>
        /// Indices of lanes within this Boundary
        /// </summary>
        public BlobArray<int> LanesIndexes;

        /// <summary>
        /// Boundary points defining the component's walkable area
        /// </summary>
        public BlobArray<float3> BoundaryPoints;
    }
    
    /// <summary>
    ///     Represents a connection between two lanes in the traffic network.
    /// </summary>
    /// <remarks>
    ///     Lightweight structure optimized for pathfinding algorithms.
    ///     Each connection represents a valid transition from the current lane
    ///     to another lane, with metadata about the connection type.
    /// </remarks>
    public struct LaneConnection
    {
        /// <summary>
        ///     Array index of the target lane in the lane graph.
        /// </summary>
        /// <remarks>
        ///     Direct array index for O(1) lane lookup. No need for hash table
        ///     or search operations - simply index into LaneBlobs[TargetLaneIndex].
        /// </remarks>
        public int TargetLaneIndex;

        /// <summary>
        ///     Type of connection encoded as byte for memory efficiency.
        /// </summary>
        /// <remarks>
        ///     Describes the geometric and logical relationship between lanes.
        ///     Used by pathfinding to prefer certain connection types or apply
        ///     different movement behaviors (e.g., slower speeds for turns).
        ///     Use TrafficLaneGraphUtility.ByteToLaneLinkType() for conversion
        ///     back to the strongly typed enum.
        /// </remarks>
        public byte LinkType;
    }

    /// <summary>
    ///     Defines a curve region within a lane for predictive vehicle speed control.
    /// </summary>
    /// <remarks>
    ///     **Purpose: **
    ///     Enables vehicles to predict and adjust speed before entering curves, creating
    ///     realistic driving behavior where vehicles slow down for tight turns and
    ///     speed up through gentle curves appropriately.
    ///     **Physics Basis: **
    ///     Based on centripetal force limits: v = sqrt(μ * g * r * banking_factor)
    ///     Where vehicles must limit speed to maintain control through curves.
    ///     **Usage in Vehicle Systems: **
    ///     - PerceptionSystem: Detect upcoming curves and set target speeds
    ///     - MovementSystem: Apply gradual speed changes approaching curves
    ///     - SpawningSystem: Avoid spawning vehicles in inappropriate curve regions
    /// </remarks>
    public struct CurveRegion
    {
        /// <summary>
        ///     Starting distance along the lane where this curve region begins (meters).
        /// </summary>
        /// <remarks>
        ///     Measured from the lane start point using cumulative distance calculations.
        ///     Vehicles use this to determine when to begin speed adjustments.
        ///     Should align with lane geometry to ensure smooth transitions.
        /// </remarks>
        public float StartDistance;

        /// <summary>
        ///     Ending distance along the lane where this curve region ends (meters).
        /// </summary>
        /// <remarks>
        ///     Vehicles can begin speeding up back to normal speed after this point.
        ///     Region length (EndDistance - StartDistance) affects deceleration planning.
        /// </remarks>
        public float EndDistance;

        /// <summary>
        ///     Recommended maximum safe speed through this curve region (m/s).
        /// </summary>
        /// <remarks>
        ///     Calculated based on:
        ///     - Curve radius and banking angle
        ///     - Road surface friction coefficient
        ///     - Safety margins for different vehicle types
        ///     - Comfort factors for passenger vehicles
        ///     Different vehicle types may apply their own modifiers to this base speed.
        /// </remarks>
        public float RecommendedSpeed;

        /// <summary>
        ///     Classification of the curve type for behavioral adjustments.
        /// </summary>
        /// <remarks>
        ///     Affects how vehicles approach and navigate the curve:
        ///     - Different deceleration profiles
        ///     - Varying safety margins
        ///     - Behavioral differences (aggressive vs. conservative drivers)
        /// </remarks>
        public CurveType CurveType;

        /// <summary>
        ///     Severity level from 0 (gentle) to 1 (extreme) for fine-grained control.
        /// </summary>
        /// <remarks>
        ///     Provides continuous scale within curve types:
        ///     - 0.0-0.3: Gentle curves (minor speed adjustment)
        ///     - 0.3-0.7: Moderate curves (significant planning needed)
        ///     - 0.7-1.0: Severe curves (major speed reduction required)
        ///     Used for smooth interpolation of vehicle behaviors.
        /// </remarks>
        public float Severity;
        
        /// <summary>
        ///     Pre-calculated turn direction for the vehicle lights system
        ///     Turn direction: 0 = straight, 1 = left, 2 = right
        ///     Calculated once during lane graph generation for efficiency
        /// </summary>
        public byte TurnDirection;
    }
    
    #endregion

    #region Enums

    /// <summary>
    ///     Classification system for different types of curves encountered in traffic.
    /// </summary>
    /// <remarks>
    ///     Each type implies different vehicle behavior patterns and speed profiles.
    ///     Based on real-world traffic engineering and driver behavior studies.
    /// </remarks>
    public enum CurveType : byte
    {
        /// <summary>
        ///     Straight section with no curvature.
        /// </summary>
        Straight = 0,

        /// <summary>
        ///     Gentle curve requiring minimal speed adjustment.
        /// </summary>
        Gentle = 1,

        /// <summary>
        ///     Moderate curve requiring noticeable speed reduction.
        /// </summary>
        Moderate = 2,

        /// <summary>
        ///     Sharp turn requiring significant speed reduction.
        /// </summary>
        Sharp = 3,

        /// <summary>
        ///     Hairpin turn requiring major speed reduction.
        /// </summary>
        Hairpin = 4,

        /// <summary>
        ///     S-curve with multiple direction changes.
        /// </summary>
        SCurve = 5,

        /// <summary>
        ///     Spiral curve with changing radius (highway on- / off-ramps).
        /// </summary>
        Spiral = 6
    }
    
    #endregion
}