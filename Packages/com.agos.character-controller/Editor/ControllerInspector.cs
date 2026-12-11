using UnityEditor;
using UnityEngine;
namespace Agos.Controller.Editor
{
    [CustomEditor(typeof(CharacterMovementProfile)),CanEditMultipleObjects]
    public sealed class ControllerInspector : UnityEditor.Editor
    {
        static readonly string[] sections={"input","movement","rotation","gaits","grounding","jumping","presentation"};
        static readonly string[] titles={"Input","Movement and momentum","Rotation","Gaits","Grounding","Jumping and air control","Visual and camera profiles"};
        static void Copy(SerializedObject source,SerializedObject destination,string key)
        {
            source.Update();destination.Update();destination.CopyFromSerializedProperty(source.FindProperty(key));destination.ApplyModifiedProperties();
        }
        internal static void CopySettings(CharacterMovementProfile from,CharacterMovementProfile to)
        {
            var source=new SerializedObject(from);var destination=new SerializedObject(to);
            foreach(var key in sections)Copy(source,destination,key);
        }
        void ResetSection(string key)
        {
            var defaults=CreateInstance<CharacterMovementProfile>();
            try
            {
                foreach(var obj in targets)
                {
                    Undo.RecordObject(obj,"Reset controller tuning");
                    if(key==null)CopySettings(defaults,(CharacterMovementProfile)obj);
                    else Copy(new SerializedObject(defaults),new SerializedObject(obj),key);
                }
            }finally{DestroyImmediate(defaults);}
            serializedObject.Update();
        }
        public override void OnInspectorGUI()
        {
            bool shared=Application.isPlaying && EditorUtility.IsPersistent(target);
            if(shared)EditorGUILayout.HelpBox("Select the character to tune its runtime instance.",MessageType.Info);
            serializedObject.Update();
            using(new EditorGUI.DisabledScope(shared))
            {
                for(int i=0;i<sections.Length;i++)
                {
                    var property=serializedObject.FindProperty(sections[i]);
                    property.isExpanded=EditorGUILayout.Foldout(property.isExpanded,titles[i],true);
                    if(!property.isExpanded)continue;
                    EditorGUI.indentLevel++;
                    var child=property.Copy();var end=property.GetEndProperty();
                    if(child.NextVisible(true))do
                    {
                        if(SerializedProperty.EqualContents(child,end))break;
                        if(sections[i]=="jumping" && !property.FindPropertyRelative("jumpEnabled").boolValue &&
                            (child.name=="extraJumps" || child.name=="bufferSeconds" || child.name=="coyoteSeconds" || child.name=="releaseMultiplier"))continue;
                        EditorGUILayout.PropertyField(child,true);
                    }while(child.NextVisible(false));
                    EditorGUI.indentLevel--;
                    if(GUILayout.Button("Reset "+titles[i])){serializedObject.ApplyModifiedProperties();ResetSection(sections[i]);}
                }
                serializedObject.ApplyModifiedProperties();
                if(GUILayout.Button("Reset all settings"))ResetSection(null);
            }
            var p=(CharacterMovementProfile)target;var m=p.movement;
            EditorGUILayout.Space();EditorGUILayout.LabelField("Theoretical values at full run",EditorStyles.boldLabel);
            float acceleration=m.instant?0:m.accelerationSeconds,stop=m.instant?0:m.stoppingSeconds;
            EditorGUILayout.LabelField($"Full speed {acceleration:F2} s   Stop {stop:F2} s / {m.speed*stop*.5f:F2} m");
            EditorGUILayout.LabelField($"90° / 180° facing {90/Mathf.Max(.01f,m.turnDegrees):F2} / {180/Mathf.Max(.01f,m.turnDegrees):F2} s");
            if(p.jumping.jumpEnabled)
            {
                float duration=p.jumping.apexSeconds*(1+1/Mathf.Sqrt(Mathf.Max(.01f,p.jumping.fallMultiplier)))/Mathf.Sqrt(Mathf.Max(.01f,p.jumping.gravityScale));
                EditorGUILayout.LabelField($"Jump {p.jumping.height:F2} m   Flight {duration:F2} s / {duration*m.speed:F2} m");
            }
            EditorGUILayout.LabelField("Estimates assume linear response, held jump and level ground.",EditorStyles.wordWrappedMiniLabel);
            if(m.speed<=0 || p.input.outerDeadzone<=p.input.deadzone || p.grounding.height<2*p.grounding.radius)
                EditorGUILayout.HelpBox("Check speed, input thresholds and capsule dimensions.",MessageType.Warning);
            if(GUILayout.Button("Save configuration as new profile"))Save(p);
        }
        internal static void Save(CharacterMovementProfile p)
        {
            var path=EditorUtility.SaveFilePanelInProject("New movement profile",p.name,"asset","Choose a new asset path");
            if(path.Length==0 || AssetDatabase.LoadMainAssetAtPath(path))return;
            var copy=Instantiate(p);copy.hideFlags=HideFlags.None;AssetDatabase.CreateAsset(copy,path);Selection.activeObject=copy;
        }
    }
    [CustomEditor(typeof(CharacterControllerCore))]
    public sealed class CoreInspector : UnityEditor.Editor
    {
        UnityEditor.Editor nested;
        void OnDisable(){if(nested)DestroyImmediate(nested);}
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var core=(CharacterControllerCore)target;
            if(core.GetComponent<ICharacterMotor>()==null && !core.motorOverride)EditorGUILayout.HelpBox("Assign a motor or add Capsule Motor.",MessageType.Warning);
            if(!Application.isPlaying || !core.Settings)return;
            EditorGUILayout.LabelField($"Measured {core.Velocity.magnitude:F2} m/s   {core.Acceleration.magnitude:F1} m/s²");
            if(GUILayout.Button("Apply assigned profile / revert runtime overrides"))core.ApplyProfile(core.profile);
            CreateCachedEditor(core.Settings,null,ref nested);nested.OnInspectorGUI();
            using(new EditorGUI.DisabledScope(!core.profile))
                if(GUILayout.Button("Commit runtime settings to assigned profile"))
                {
                    Undo.RecordObject(core.profile,"Commit controller tuning");
                    ControllerInspector.CopySettings(core.Settings,core.profile);
                    EditorUtility.SetDirty(core.profile);AssetDatabase.SaveAssetIfDirty(core.profile);
                }
        }
    }
}
