using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Billiards.EditorTools
{
    /// <summary>Fills private [SerializeField] references from code and fails loudly on a wrong name or a null.</summary>
    internal static class Wiring
    {
        public static void Set(Object target, string field, Object value)
        {
            if (value == null) throw new ArgumentNullException($"{target.GetType().Name}.{field}");
            Edit(target, field, property =>
            {
                property.objectReferenceValue = value;
                if (property.objectReferenceValue == null)
                    throw new ArgumentException($"{target.GetType().Name}.{field} does not accept a {value.GetType().Name}");
            });
        }

        public static void SetArray<T>(Object target, string field, IReadOnlyList<T> values) where T : Object
        {
            Edit(target, field, property =>
            {
                property.arraySize = values.Count;
                for (int i = 0; i < values.Count; i++)
                {
                    if (values[i] == null) throw new ArgumentNullException($"{target.GetType().Name}.{field}[{i}]");
                    property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
                }
            });
        }

        /// <summary>For a list of plain classes, whose fields are set afterwards.</summary>
        public static void SetSize(Object target, string field, int size)
        {
            Edit(target, field, property => property.arraySize = size);
        }

        private static void Edit(Object target, string field, Action<SerializedProperty> change)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null) throw new MissingFieldException(target.GetType().Name, field);
            change(property);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
