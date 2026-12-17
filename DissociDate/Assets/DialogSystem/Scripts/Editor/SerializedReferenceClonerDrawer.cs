using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using UnityEditor;
using UnityEngine;

internal static class SerializedReferenceClonerDrawer
{
    // ------------------------------------------------------------------
    //  Recorre TODO el subárbol de 'arrayProp', encuentra todas las
    //  referencias [SerializeReference], y clona las que se repitan.
    //  Esto arregla el bug del "+" de Unity, que copia la REFERENCIA
    //  en vez de los datos.
    // ------------------------------------------------------------------
    public static void FixDuplicateReferences(SerializedProperty arrayProp)
    {
        if (arrayProp == null) return;

        var managedRefs = new List<(SerializedProperty prop, object value)>();
        CollectManagedRefs(arrayProp, managedRefs);
        if (managedRefs.Count == 0) return;

        var seen = new HashSet<object>(RefEqComparer.Instance);
        bool modified = false;

        foreach (var (prop, _) in managedRefs)
        {
            // Leemos el valor ACTUAL (puede haber cambiado si antes
            // clonamos un padre en esta misma pasada)
            object current;
            try { current = prop.managedReferenceValue; }
            catch { continue; }

            if (current == null) continue;
            if (seen.Add(current)) continue;   // primera vez → OK

            var clone = DeepClone(current);
            if (clone == null || ReferenceEquals(clone, current)) continue;

            prop.managedReferenceValue = clone;
            seen.Add(clone);
            modified = true;
        }

        if (modified)
            arrayProp.serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------
    //  Recolecta recursivamente todas las propiedades ManagedReference
    //  dentro de un SerializedProperty (arrays, listas, campos anidados).
    // ------------------------------------------------------------------
    private static void CollectManagedRefs(
        SerializedProperty root,
        List<(SerializedProperty, object)> results)
    {
        if (root.propertyType == SerializedPropertyType.ManagedReference)
        {
            object rv;
            try { rv = root.managedReferenceValue; }
            catch { rv = null; }
            if (rv != null) results.Add((root.Copy(), rv));
        }

        if (!root.hasChildren) return;

        // Tipos que NUNCA contienen ManagedReference
        switch (root.propertyType)
        {
            case SerializedPropertyType.String:
            case SerializedPropertyType.ObjectReference:
            case SerializedPropertyType.Enum:
            case SerializedPropertyType.Integer:
            case SerializedPropertyType.Float:
            case SerializedPropertyType.Boolean:
            case SerializedPropertyType.Color:
            case SerializedPropertyType.Vector2:
            case SerializedPropertyType.Vector3:
            case SerializedPropertyType.Vector4:
            case SerializedPropertyType.Rect:
            case SerializedPropertyType.Bounds:
            case SerializedPropertyType.Quaternion:
                return;
        }

        var it = root.Copy();
        var end = it.GetEndProperty();
        bool enterChildren = true;

        while (it.NextVisible(enterChildren) &&
               !SerializedProperty.EqualContents(it, end))
        {
            if (it.propertyType == SerializedPropertyType.ManagedReference)
            {
                object rv;
                try { rv = it.managedReferenceValue; }
                catch { rv = null; }
                if (rv != null) results.Add((it.Copy(), rv));
                enterChildren = true;
            }
            else if (it.propertyType == SerializedPropertyType.Generic || it.isArray)
            {
                enterChildren = true;
            }
            else
            {
                enterChildren = false;
            }
        }
    }

    // ------------------------------------------------------------------
    //  Clon profundo por reflexión.
    //  - Primitivos/string/enum: se copian tal cual.
    //  - UnityEngine.Object (assets): se reutiliza la misma referencia.
    //  - Arrays y List<T>: se crean nuevos y se clona cada elemento.
    //  - Clases [Serializable]: se crea instancia (saltándose el ctor si
    //    hace falta con FormatterServices) y se copian sus campos.
    // ------------------------------------------------------------------
    public static object DeepClone(object source)
    {
        if (source == null) return null;
        var type = source.GetType();

        if (type.IsPrimitive || type.IsEnum || source is string || source is decimal)
            return source;
        if (source is UnityEngine.Object) return source;

        object clone;
        try
        {
            clone = FormatterServices.GetUninitializedObject(type);
        }
        catch
        {
            try { clone = Activator.CreateInstance(type); }
            catch { return source; }
        }

        const BindingFlags flags =
            BindingFlags.Public |
            BindingFlags.NonPublic |
            BindingFlags.Instance;

        foreach (var f in type.GetFields(flags))
        {
            if (f.IsInitOnly) continue;
            if (f.IsDefined(typeof(NonSerializedAttribute), true)) continue;
            if (!f.IsPublic && !f.IsDefined(typeof(SerializeField), true)) continue;

            try
            {
                var v = f.GetValue(source);
                f.SetValue(clone, DeepCloneValue(v));
            }
            catch { /* campo problemático: se ignora */ }
        }
        return clone;
    }

    private static object DeepCloneValue(object value)
    {
        if (value == null) return null;
        var type = value.GetType();

        if (type.IsPrimitive || type.IsEnum || value is string || value is decimal)
            return value;
        if (value is UnityEngine.Object) return value;

        // Array
        if (value is Array array)
        {
            var elemType = type.GetElementType();
            var arr = Array.CreateInstance(elemType, array.Length);
            for (int i = 0; i < array.Length; i++)
                arr.SetValue(DeepCloneValue(array.GetValue(i)), i);
            return arr;
        }

        // List<T> / IList
        if (value is IList list)
        {
            try
            {
                var lst = (IList)Activator.CreateInstance(type);
                foreach (var item in list)
                    lst.Add(DeepCloneValue(item));
                return lst;
            }
            catch { return value; }
        }

        return DeepClone(value);
    }

    private sealed class RefEqComparer : IEqualityComparer<object>
    {
        public static readonly RefEqComparer Instance = new RefEqComparer();
        public new bool Equals(object x, object y) => ReferenceEquals(x, y);
        public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
    }
}