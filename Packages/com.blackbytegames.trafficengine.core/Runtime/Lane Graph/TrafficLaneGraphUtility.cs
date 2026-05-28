// Copyright © Blackbyte Games
// TrafficEngine - DOTS bridge for LaneGraph integration
// All rights reserved.

using LaneGraph;
using Unity.Burst;

namespace TrafficEngine
{
    /// <summary>
    ///     Utility class providing conversion methods between LaneGraph enums and optimized byte representations.
    /// </summary>
    [BurstCompile]
    public static class TrafficLaneGraphUtility
    {
        /// <summary>
        ///     Converts LaneState enum to byte for blob storage.
        /// </summary>
        /// <param name="state">Lane state to convert</param>
        /// <returns>Byte representation of the lane state</returns>
        /// <remarks>
        ///     Simple cast operation with no validation - assumes enum values fit in the byte range.
        ///     Used during blob creation and state updates from LaneGraphManager.
        /// </remarks>
        public static byte LaneStateToByte(LaneState state)
        {
            return (byte)state;
        }

        /// <summary>
        ///     Converts byte back to LaneState enum for type-safe usage.
        /// </summary>
        /// <param name="state">Byte representation to convert</param>
        /// <returns>Strongly typed lane state</returns>
        /// <remarks>
        ///     Used by systems that need to perform enum-based logic (switch statements, etc.)
        ///     rather than direct byte comparisons for readability.
        /// </remarks>
        public static LaneState ByteToLaneState(byte state)
        {
            return (LaneState)state;
        }

        /// <summary>
        ///     Converts LaneDirection enum to byte for blob storage.
        /// </summary>
        /// <param name="direction">Lane direction to convert</param>
        /// <returns>Byte representation of the lane direction</returns>
        public static byte LaneDirectionToByte(LaneDirection direction)
        {
            return (byte)direction;
        }

        /// <summary>
        ///     Converts byte back to LaneDirection enum for type-safe usage.
        /// </summary>
        /// <param name="direction">Byte representation to convert</param>
        /// <returns>Strongly typed the lane direction</returns>
        public static LaneDirection ByteToLaneDirection(byte direction)
        {
            return (LaneDirection)direction;
        }

        /// <summary>
        ///     Converts LaneTags flags enum to byte for blob storage.
        /// </summary>
        /// <param name="tags">Lane tags to convert</param>
        /// <returns>Byte representation preserving flag combinations</returns>
        /// <remarks>
        ///     Preserves bitwise flag operations in byte form for efficient
        ///     vehicle compatibility checks using bitwise AND operations.
        /// </remarks>
        public static byte LaneTagsToByte(LaneTags tags)
        {
            return (byte)tags;
        }

        /// <summary>
        ///     Converts byte back to LaneTags enum for type-safe flag operations.
        /// </summary>
        /// <param name="tags">Byte representation to convert</param>
        /// <returns>Strongly typed lane tags with flag support</returns>
        public static LaneTags ByteToLaneTags(byte tags)
        {
            return (LaneTags)tags;
        }

        /// <summary>
        ///     Converts LaneLinkType flags enum to byte for blob storage.
        /// </summary>
        /// <param name="linkType">Link type to convert</param>
        /// <returns>Byte representation preserving flag combinations</returns>
        public static byte LaneLinkTypeToByte(LaneLinkType linkType)
        {
            return (byte)linkType;
        }

        /// <summary>
        ///     Converts byte back to LaneLinkType enum for type-safe flag operations.
        /// </summary>
        /// <param name="linkType">Byte representation to convert</param>
        /// <returns>Strongly typed link type with flag support</returns>
        public static LaneLinkType ByteToLaneLinkType(byte linkType)
        {
            return (LaneLinkType)linkType;
        }
    }
}