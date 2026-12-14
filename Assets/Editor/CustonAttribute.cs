using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

[CustomPropertyDrawer(typeof(FSAAttribute))]
public class FixedSizeDrawer : PropertyDrawer
{
    public override VisualElement CreatePropertyGUI(SerializedProperty property)
    {
        if (!property.isArray ||
            property.propertyType == SerializedPropertyType.String)
        {
            return new Label("FixedSize requires an Array or List.");
        }

        int size = ((FSAAttribute)attribute).Size;

        if (property.arraySize != size)
        {
            property.arraySize = size;
            property.serializedObject.ApplyModifiedProperties();
        }

        var foldout = new Foldout
        {
            text = $"{property.displayName} ({size})",
            value = property.isExpanded
        };

        for (int i = 0; i < size; i++)
        {
            foldout.Add(
                new PropertyField(
                    property.GetArrayElementAtIndex(i)
                )
            );
        }

        foldout.RegisterValueChangedCallback(evt =>
        {
            property.isExpanded = evt.newValue;
        });

        return foldout;
    }
}
[CustomPropertyDrawer(typeof(MXLAttribute))]
public class MaxSizeDrawer : PropertyDrawer
{
    public override VisualElement CreatePropertyGUI(SerializedProperty property)
    {
        if (!property.isArray ||
            property.propertyType == SerializedPropertyType.String)
        {
            return new Label("MaxSize requires an Array or List.");
        }

        int size = ((MXLAttribute)attribute).Size;

        if (property.arraySize > size)
        {
            property.arraySize = size;
            property.serializedObject.ApplyModifiedProperties();
        }

        var foldout = new Foldout
        {
            text = $"{property.displayName} ({size})",
            value = property.isExpanded
        };

        for (int i = 0; i < size; i++)
        {
            foldout.Add(
                new PropertyField(
                    property.GetArrayElementAtIndex(i)
                )
            );
        }

        foldout.RegisterValueChangedCallback(evt =>
        {
            property.isExpanded = evt.newValue;
        });

        return foldout;
    }
}