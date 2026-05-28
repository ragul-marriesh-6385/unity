// Copyright © Blackbyte Games
// TrafficEngine - DOTS bridge for LaneGraph integration
// All rights reserved.

using System;
using System.Collections.Generic;
using System.Linq;
using LaneGraph;
using LaneGraph.Editor;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace TrafficEngine.Vehicle.Editor
{
    /// <summary>
    ///     Custom property drawer for LaneTags that displays user-friendly names instead of enum names
    /// </summary>
    [CustomPropertyDrawer(typeof(LaneTags))]
    public class TrafficLaneTagsPropertyDrawer : PropertyDrawer
    {
        /// <summary>
        ///     Cached display options to avoid regenerating every frame
        /// </summary>
        private static string[] _cachedDisplayOptions;

        private static LaneTags[] _cachedEnumValues;
        private static bool _cacheValid;

        /// <summary>
        ///     Draws the property field with custom display names
        /// </summary>
        /// <param name="position">Rectangle on the screen to use for the property GUI</param>
        /// <param name="property">The SerializedProperty to make the custom GUI for</param>
        /// <param name="label">The label of this property</param>
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            ValidateCache();

            EditorGUI.BeginProperty(position, label, property);

            var currentValue = (LaneTags)property.enumValueFlag;

            if (IsMultiSelectEnum())
            {
                DrawMultiSelectField(position, property, label, currentValue);
            }
            else
            {
                DrawSingleSelectField(position, property, label, currentValue);
            }

            EditorGUI.EndProperty();
        }

        /// <summary>
        ///     Draws a single-select dropdown field
        /// </summary>
        /// <param name="position">GUI rectangle</param>
        /// <param name="property">Serialized property</param>
        /// <param name="label">Property label</param>
        /// <param name="currentValue">Current enum value</param>
        private void DrawSingleSelectField(Rect position, SerializedProperty property, GUIContent label, LaneTags currentValue)
        {
            int selectedIndex = Array.IndexOf(_cachedEnumValues, currentValue);
            if (selectedIndex == -1) selectedIndex = 0;

            EditorGUI.BeginChangeCheck();
            int newIndex = EditorGUI.Popup(position, label.text, selectedIndex, _cachedDisplayOptions);

            if (EditorGUI.EndChangeCheck() && newIndex >= 0 && newIndex < _cachedEnumValues.Length)
            {
                property.enumValueFlag = (int)_cachedEnumValues[newIndex];
            }
        }

        /// <summary>
        ///     Draws a multi-select flags field
        /// </summary>
        /// <param name="position">GUI rectangle</param>
        /// <param name="property">Serialized property</param>
        /// <param name="label">Property label</param>
        /// <param name="currentValue">Current enum value</param>
        private void DrawMultiSelectField(Rect position, SerializedProperty property, GUIContent label, LaneTags currentValue)
        {
            string[] flagOptions = GetFlagDisplayOptions();

            EditorGUI.BeginChangeCheck();

            int currentMask = (int)currentValue;
            int newMask = EditorGUI.MaskField(position, label.text, currentMask, flagOptions);

            if (EditorGUI.EndChangeCheck())
            {
                property.enumValueFlag = newMask;
            }
        }

        /// <summary>
        ///     Gets display options for flag-based multi-select
        /// </summary>
        /// <returns>Array of display option strings</returns>
        private string[] GetFlagDisplayOptions()
        {
            var settings = LaneGraphProjectSettings.instance;
            var allTags = Enum.GetValues(typeof(LaneTags)).Cast<LaneTags>()
                .Where(tag => tag != LaneTags.None)
                .ToArray();

            return allTags
                .Select(tag => settings.GetTagDisplayName(tag))
                .Where(displayName => !string.IsNullOrEmpty(displayName))
                .ToArray();
        }

        /// <summary>
        ///     Determines if this is a multi-select enum (has Flags attribute)
        /// </summary>
        /// <returns>True if enum has a Flags attribute</returns>
        private bool IsMultiSelectEnum()
        {
            if (fieldInfo != null)
            {
                var enumType = fieldInfo.FieldType;
                if (enumType.IsEnum)
                {
                    return enumType.GetCustomAttributes(typeof(FlagsAttribute), false).Length > 0;
                }
            }

            return typeof(LaneTags).GetCustomAttributes(typeof(FlagsAttribute), false).Length > 0;
        }

        /// <summary>
        ///     Validates and rebuilds the cache if necessary
        /// </summary>
        private void ValidateCache()
        {
            if (_cacheValid && _cachedDisplayOptions != null && _cachedEnumValues != null)
                return;

            RebuildCache();
        }

        /// <summary>
        ///     Rebuilds the cached display options and enum values
        /// </summary>
        private void RebuildCache()
        {
            try
            {
                var settings = LaneGraphProjectSettings.instance;
                var enumValues = Enum.GetValues(typeof(LaneTags)).Cast<LaneTags>().ToArray();

                var displayList = new List<string>();
                var valuesList = new List<LaneTags>();

                foreach (var enumValue in enumValues)
                {
                    if (enumValue == LaneTags.None && !IsMultiSelectEnum())
                        continue;

                    string displayName = settings.GetTagDisplayName(enumValue);

                    if (string.IsNullOrEmpty(displayName))
                        continue;

                    displayList.Add(displayName);
                    valuesList.Add(enumValue);
                }

                _cachedDisplayOptions = displayList.ToArray();
                _cachedEnumValues = valuesList.ToArray();
                _cacheValid = true;
            }
            catch (Exception ex)
            {
                var enumValues = Enum.GetValues(typeof(LaneTags)).Cast<LaneTags>().ToArray();
                _cachedDisplayOptions = enumValues.Select(e => ObjectNames.NicifyVariableName(e.ToString())).ToArray();
                _cachedEnumValues = enumValues;
                _cacheValid = true;
                Debug.LogError($"LaneTagsPropertyDrawer: Failed to rebuild cache - {ex.Message}");
            }
        }

        /// <summary>
        ///     Invalidates the cache when settings might have changed
        /// </summary>
        [DidReloadScripts]
        private static void OnScriptsReloaded()
        {
            _cacheValid = false;
        }

        /// <summary>
        ///     Gets the height required for this property
        /// </summary>
        /// <param name="property">The SerializedProperty</param>
        /// <param name="label">The label of this property</param>
        /// <returns>Height in pixels</returns>
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight;
        }
    }
}