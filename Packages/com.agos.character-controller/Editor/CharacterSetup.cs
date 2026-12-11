using System;
using UnityEditor;
using UnityEngine;
namespace Agos.Controller.Editor
{
    public sealed class CharacterSetup : EditorWindow
    {
        GameObject model;
        CharacterMovementProfile profile;
        [MenuItem("Tools/Character Framework/Setup Character")]
        static void Open(){var w=GetWindow<CharacterSetup>("Setup Character");w.model=Selection.activeGameObject;}
        void OnGUI()
        {
            model=(GameObject)EditorGUILayout.ObjectField("Optional model to copy",model,typeof(GameObject),true);
            profile=(CharacterMovementProfile)EditorGUILayout.ObjectField("Movement profile",profile,typeof(CharacterMovementProfile),false);
            if(GUILayout.Button("Create new controller prefab"))
            {
                string path=EditorUtility.SaveFilePanelInProject("New character","Character","prefab","Choose a new prefab path");
                if(path.Length==0 || AssetDatabase.LoadMainAssetAtPath(path))return;
                var root=Create(model,profile);
                try{PrefabUtility.SaveAsPrefabAsset(root,path);}finally{DestroyImmediate(root);}
                Selection.activeObject=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
        }
        public static GameObject Create(GameObject model,CharacterMovementProfile profile)
        {
            var root=new GameObject("Character");
            root.AddComponent<CapsuleMotor>();
            var core=root.AddComponent<CharacterControllerCore>();core.profile=profile?profile:AssetDatabase.LoadAssetAtPath<CharacterMovementProfile>("Packages/com.agos.character-controller/Runtime/Presets/Action Adventure.asset");
            var pivot=new GameObject("VisualRoot").transform;pivot.SetParent(root.transform,false);
            var body=model?Instantiate(model):GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.SetParent(pivot,false);
            if(!model){DestroyImmediate(body.GetComponent<Collider>());body.transform.localScale=new Vector3(.6f,.9f,.6f);body.transform.localPosition=Vector3.up*.9f;}
            var animator=body.GetComponentInChildren<Animator>();
            if(animator){var driver=animator.gameObject.GetComponent<CharacterAnimationDriver>()??animator.gameObject.AddComponent<CharacterAnimationDriver>();driver.core=core;driver.profile=AssetDatabase.LoadAssetAtPath<CharacterAnimationProfile>("Packages/com.agos.character-controller/Runtime/Presets/Locomotion.asset");}
            var anchor=new GameObject("CameraTarget").transform;anchor.SetParent(root.transform,false);anchor.localPosition=Vector3.up*1.55f;
            var lean=root.AddComponent<CharacterProceduralMotion>();lean.core=core;lean.pivot=pivot;
            root.AddComponent<CharacterActions>();root.AddComponent<CharacterFeedback>();root.AddComponent<CharacterControllerDebugger>();
            var adapter=Type.GetType("Agos.Controller.CharacterActionInput, Agos.Controller.InputSystem");
            if(adapter!=null)root.AddComponent(adapter);
            return root;
        }
    }
}
