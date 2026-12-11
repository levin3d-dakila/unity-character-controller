using UnityEngine;
using UnityEditor;
namespace Agos.Controller.Editor
{
    [CustomPropertyDrawer(typeof(ResponseCurve))]
    public sealed class ResponseCurveDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect rect,SerializedProperty property,GUIContent label)
        {
            var samples=property.FindPropertyRelative("samples");
            bool duration=property.name=="turnDurationResponse";
            var curve=duration?AnimationCurve.Linear(0,1,1,1):AnimationCurve.Linear(0,0,1,1);
            if(samples.arraySize>=2)
            {
                var keys=new Keyframe[samples.arraySize];
                for(int i=0;i<keys.Length;i++)keys[i]=new Keyframe((float)i/(keys.Length-1),samples.GetArrayElementAtIndex(i).floatValue);
                curve=new AnimationCurve(keys);
            }
            label.tooltip=duration?"Turn-duration multiplier by angular change (0 to 180 degrees).":"Normalized progress by elapsed time. The profile stores 33 uniformly spaced samples.";
            EditorGUI.BeginProperty(rect,label,property);
            EditorGUI.BeginChangeCheck();
            curve=EditorGUI.CurveField(rect,label,curve);
            if(EditorGUI.EndChangeCheck())
            {
                samples.arraySize=33;
                for(int i=0;i<33;i++)samples.GetArrayElementAtIndex(i).floatValue=curve.Evaluate(i/32f);
            }
            EditorGUI.EndProperty();
        }
    }
}
