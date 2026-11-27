#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(Weapon))]
[CanEditMultipleObjects]
public class WeaponEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Dibuja todo excepto los campos que gestionamos manualmente
        DrawPropertiesExcluding(serializedObject,
            "m_Script",
            "bulletType",
            "bulletSize",
            "maxPenetrations",
            "pelletCount", "spreadAngle",
            "projectilePrefab", "projectileSpeed", "projectileLifetime",
            "tracerPrefab"
        );

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Bullet Behaviour", EditorStyles.boldLabel);

        var bulletTypeProp = serializedObject.FindProperty("bulletType");
        if (bulletTypeProp == null)
        {
            EditorGUILayout.HelpBox(
                "No se encontró el campo 'bulletType' en Weapon.cs.\n" +
                "Añádelo como public BulletType bulletType;",
                MessageType.Error);
            serializedObject.ApplyModifiedProperties();
            return;
        }

        EditorGUILayout.PropertyField(bulletTypeProp);
        EditorGUILayout.Space(4);

        // Soporte multi-edición: si los objetos seleccionados tienen distinto bulletType,
        // no mostramos campos condicionales para evitar confusión.
        if (bulletTypeProp.hasMultipleDifferentValues)
        {
            EditorGUILayout.HelpBox(
                "Los objetos seleccionados tienen distintos tipos de bala.\n" +
                "Selecciona uno solo para ver sus parámetros específicos.",
                MessageType.Warning);
            serializedObject.ApplyModifiedProperties();
            return;
        }

        var bt = (BulletType)bulletTypeProp.enumValueIndex;

        switch (bt)
        {
            case BulletType.Normal:
                DrawProperty("bulletSize");
                DrawProperty("tracerPrefab");
                EditorGUILayout.HelpBox("Normal: 1 SphereCast, daña a un solo enemigo.", MessageType.Info);
                break;

            case BulletType.Penetration:
                EditorGUILayout.LabelField("Penetration", EditorStyles.boldLabel);
                DrawProperty("bulletSize");
                DrawProperty("maxPenetrations");
                DrawProperty("tracerPrefab");
                break;

            case BulletType.Shotgun:
                EditorGUILayout.LabelField("Perdigón", EditorStyles.boldLabel);
                DrawProperty("bulletSize");
                DrawProperty("pelletCount");
                DrawProperty("spreadAngle");
                DrawProperty("tracerPrefab");
                break;

            case BulletType.Projectile:
                EditorGUILayout.LabelField("Projectile", EditorStyles.boldLabel);
                DrawProperty("projectilePrefab");
                DrawProperty("projectileSpeed");
                DrawProperty("projectileLifetime");
                EditorGUILayout.HelpBox("El tamaño del proyectil se toma del Collider del prefab.", MessageType.Info);
                break;
        }

        serializedObject.ApplyModifiedProperties();
    }

    /// <summary>
    /// Helper para dibujar una propiedad con seguridad, mostrando un error claro
    /// si el campo no existe en Weapon.cs (por ejemplo, si se renombró).
    /// </summary>
    private void DrawProperty(string propertyName)
    {
        var prop = serializedObject.FindProperty(propertyName);
        if (prop != null)
        {
            EditorGUILayout.PropertyField(prop);
        }
        else
        {
            EditorGUILayout.HelpBox(
                $"No se encontró el campo '{propertyName}' en Weapon.cs.",
                MessageType.Error);
        }
    }
}
#endif