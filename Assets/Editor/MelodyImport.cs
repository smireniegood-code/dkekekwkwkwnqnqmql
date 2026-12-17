using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

// Build generated Unity objects only in the editor. Keep the portrait path
// available for checkouts that have no licensed FBX.
public static class MelodyImport {
    const string Dir="Assets/Characters/Melody/";
    const string Model=Dir+"Melody.fbx";
    const string Controller=Dir+"Melody.controller";
    const string Prefab="Assets/Resources/MelodyRig.prefab";

    static string SourceBone(string human) {
        switch(human){
            case "Chest":return "Spine1";
            case "UpperChest":return "Spine2";
            case "Jaw":return null;
        }
        foreach(string side in new[]{"Left","Right"}){
            if(!human.StartsWith(side,StringComparison.Ordinal))continue;
            string part=human.Substring(side.Length);
            switch(part){
                case "UpperArm":return side+"Arm";
                case "LowerArm":return side+"ForeArm";
                case "UpperLeg":return side+"UpLeg";
                case "LowerLeg":return side+"Leg";
                case "Toes":return side+"ToeBase";
            }
            int digit=0;
            foreach(string segment in new[]{"Proximal","Intermediate","Distal"}){
                digit++;
                if(part.EndsWith(segment,StringComparison.Ordinal))
                    return side+"Hand"+part.Substring(0,part.Length-segment.Length).Replace("Little","Pinky")+digit;
            }
        }
        return human;
    }

    static void ConfigureModel(){
        var importer=(ModelImporter)AssetImporter.GetAtPath(Model);
        if(importer==null)throw new IOException("Import missing "+Model);
        importer.animationType=ModelImporterAnimationType.Human;
        importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation=true;
        importer.importBlendShapes=true;
        importer.optimizeGameObjects=false; // retain anchors and dynamic hair bones
        importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
        importer.materialName=ModelImporterMaterialName.BasedOnMaterialName;
        importer.materialLocation=ModelImporterMaterialLocation.InPrefab;
        importer.SaveAndReimport();

        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        var bones=new HashSet<string>(model.GetComponentsInChildren<Transform>(true).Select(b=>b.name));
        var mapping=new List<HumanBone>();
        for(int i=0;i<(int)HumanBodyBones.LastBone;i++){
            string source=SourceBone(((HumanBodyBones)i).ToString());
            if(source==null||!bones.Contains(source)){
                if(HumanTrait.RequiredBone(i))throw new InvalidDataException("Missing bone "+source);
                continue;
            }
            mapping.Add(new HumanBone {boneName=source,humanName=HumanTrait.BoneName[i],
                limit=new HumanLimit {useDefaultValues=true}});
        }
        var description=importer.humanDescription;
        description.human=mapping.ToArray();
        importer.humanDescription=description;
        var takes=importer.defaultClipAnimations;
        foreach(var take in takes){
            take.name=take.name.Substring(take.name.LastIndexOf('|')+1);
            take.loopTime=take.name.StartsWith("Idle",StringComparison.Ordinal);
            take.keepOriginalOrientation=true;
            take.lockRootRotation=true;
            take.lockRootHeightY=true;
            take.lockRootPositionXZ=true;
            if(take.name=="IdleWaiting"){
                take.hasAdditiveReferencePose=true;
                take.additiveReferencePoseFrame=take.firstFrame;
            }
        }
        importer.clipAnimations=takes;
        importer.SaveAndReimport();
    }

    static AnimatorController BuildController(){
        var clips=AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>()
            .Where(c=>!c.name.StartsWith("__preview__",StringComparison.Ordinal))
            .ToDictionary(c=>c.name);
        foreach(var clip in clips.Values)
            if(!clip.humanMotion||clip.length<=0)throw new InvalidDataException("Invalid humanoid motion "+clip.name);
        if(clips.Count!=35)throw new InvalidDataException("Expected 35 motions, got "+clips.Count);

        // Respect existing controllers, including artist-authored transitions.
        var existing=AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
        if(existing!=null)return existing;
        var controller=AnimatorController.CreateAnimatorControllerAtPath(Controller);
        foreach(string f in new[]{"Drunkenness","LookWeight","Blink","Mood"})
            controller.AddParameter(f,AnimatorControllerParameterType.Float);
        foreach(string i in new[]{"Pose","Action","Reaction","IdleVariant"})
            controller.AddParameter(i,AnimatorControllerParameterType.Int);
        foreach(string b in new[]{"Speaking","HoldingGlass","HoldingBottle"})
            controller.AddParameter(b,AnimatorControllerParameterType.Bool);

        var machine=controller.layers[0].stateMachine;
        var rest=new BlendTree {name="Rest",blendType=BlendTreeType.Simple1D,
            blendParameter="Drunkenness",useAutomaticThresholds=false};
        AssetDatabase.AddObjectToAsset(rest,controller);
        rest.AddChild(clips["IdleRelaxed"],0);
        rest.AddChild(clips["IdleCurious"],.35f);
        rest.AddChild(clips["IdleHandsOnTable"],.7f);
        rest.AddChild(clips["IdleCheeks"],1f);
        var idle=machine.AddState("Idle");
        idle.motion=rest;
        machine.defaultState=idle;

        AnimatorState State(string name,float seconds=0){
            var st=machine.AddState(name);
            st.motion=clips[name];
            if(seconds>0)st.speed=clips[name].length/seconds;
            return st;
        }
        void Route(int action,AnimatorState state,int variant=-1,int pose=-1){
            var t=machine.AddAnyStateTransition(state);
            t.hasExitTime=false;
            t.canTransitionToSelf=false;
            t.hasFixedDuration=true;
            t.duration=.16f;
            t.AddCondition(AnimatorConditionMode.Equals,action,"Action");
            if(variant>=0)t.AddCondition(AnimatorConditionMode.Equals,variant,"Reaction");
            if(pose>=0)t.AddCondition(AnimatorConditionMode.Equals,pose,"Pose");
        }

        // Welcome plays once, then the menu settles into the looping rest tree.
        var hello=State("Welcome1");
        machine.defaultState=hello;
        var settle=hello.AddTransition(idle);
        settle.hasExitTime=true;
        settle.exitTime=.93f;
        settle.duration=.07f;
        settle.AddCondition(AnimatorConditionMode.Equals,Match.MENU,"Action");
        foreach(int state in new[]{Match.READY,Match.LIFT,Match.RECAP})Route(state,idle);
        Route(Match.FILL,State("Pour",5.4f));
        Route(Match.VISIT,State("ReactionSurprised",2.65f));
        Route(Match.SPIN,State("ReactionSuspicious",1.55f));
        Route(Match.RESULT,State("ReactionConfused",1.63f),-1,5);
        Route(Match.RESULT,State("ReactionHappy",1.63f),-1,4);
        Route(Match.CREDITS,State("Welcome3"));
        for(int i=0;i<3;i++){
            Route(Match.PICK,State(new[]{"ConfidentPick","HesitantPick","PlayfulPick"}[i],1.65f),i);
            Route(Match.DRINK,State(new[]{"DrinkCalm","DrinkSurprised","DrinkTired"}[i],Match.DrinkSeconds),i);
            Route(Match.REACT,State(new[]{"ReactionStrong","ReactionDizzy","ReactionAngry"}[i],1.85f),i,5);
            Route(Match.REACT,State(new[]{"ReactionSweet","ReactionEmbarrassed","ReactionLaugh"}[i],1.85f),i,4);
            var win=State("Victory"+(i+1),2.12f);
            var loss=State("Defeat"+(i+1),3.12f);
            Route(Match.FALL,win,i,16);
            foreach(int n in new[]{5,32,33,34,35})Route(Match.FALL,loss,i,n);
        }
        Route(Match.REACT,State("ReactionVictory",1.85f),-1,14);
        Route(Match.END,State("ReactionDefeat"),-1,15);
        Route(Match.END,State("Welcome2"),-1,16);
        Route(Match.END,State("ReactionSleepy"),-1,14);
        // Returning home from any interrupted action must not strand the rig.
        foreach(var child in machine.states){
            if(child.state==hello||child.state==idle)continue;
            var back=child.state.AddTransition(idle);
            back.hasExitTime=false;
            back.hasFixedDuration=true;
            back.duration=.25f;
            back.AddCondition(AnimatorConditionMode.Equals,Match.MENU,"Action");
        }

        controller.AddLayer("Breathing");
        var layers=controller.layers;
        layers[0].iKPass=true;
        layers[1].blendingMode=AnimatorLayerBlendingMode.Additive;
        layers[1].defaultWeight=.2f;
        var breath=layers[1].stateMachine.AddState("Sway");
        breath.motion=clips["IdleWaiting"];
        layers[1].stateMachine.defaultState=breath;
        controller.layers=layers;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    static Material Surface(string name,Texture2D atlas,Shader shader){
        string path=Dir+"Materials/"+name+".mat";
        var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(existing!=null && name!="MelodyClips")return existing;
        Color color;
        float glow=0;
        switch(name){
            case "MelodySkin":case "MelodyEyes":color=Color.white;break;
            case "MelodyHair":color=new Color(.07f,.23f,.91f);break;
            case "MelodyHairShadow":color=new Color(.04f,.1f,.53f);break;
            case "MelodyHairLight":color=new Color(.08f,.49f,1);glow=.2f;break;
            case "MelodyClothes":color=new Color(.09f,.12f,.2f);break;
            case "MelodyGloves":color=new Color(.035f,.055f,.1f);break;
            case "MelodyClips":color=Color.white;glow=.26f;break;
            case "MelodyEmission":color=new Color(.22f,.84f,1);glow=.63f;break;
            default:throw new InvalidDataException("Missing material mapping "+name);
        }
        var enamel = name=="MelodyClips" ? AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"Textures/ClipEnamel.png") : null;
        if(name=="MelodyClips" && !enamel)throw new InvalidDataException("Missing ClipEnamel.png");
        var material=existing ? existing : new Material(shader){name=name};
        material.color=color;
        if(enamel)material.mainTexture=enamel;
        if(name=="MelodySkin"||name=="MelodyEyes")material.mainTexture=atlas;
        material.SetFloat("_Glow",glow);
        material.SetFloat("_Face",name=="MelodySkin"?1:0);
        material.SetFloat("_Hair",name.StartsWith("MelodyHair",StringComparison.Ordinal)?1:0);
        if(name=="MelodyEyes"||glow>0)material.SetFloat("_Outline",0);
        if(existing)EditorUtility.SetDirty(material);
        else AssetDatabase.CreateAsset(material,path);
        return material;
    }

    [MenuItem("Melody/Prepare character")]
    public static void Prepare(){
        if(!File.Exists(Model)){
            Debug.LogWarning("Melody.fbx missing. Keeping the existing character fallback.");
            return;
        }
        var shader=Shader.Find("Melody/Toon");
        var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"Textures/MelodyFace.png");
        if(!shader||!atlas)throw new InvalidDataException("Missing Melody/Toon or MelodyFace.png");
        if(!AssetDatabase.IsValidFolder(Dir+"Materials"))
            AssetDatabase.CreateFolder(Dir.TrimEnd('/'),"Materials");
        ConfigureModel();
        var root=new GameObject("MelodyRig");
        try {
            var instance=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model),root.transform,false);
            instance.name="Melody";
            var actor=instance.GetComponent<Animator>();
            if(actor==null||actor.avatar==null||!actor.avatar.isValid||!actor.avatar.isHuman)
                throw new InvalidDataException("Avatar is not a valid Humanoid");
            var left=actor.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var right=actor.GetBoneTransform(HumanBodyBones.RightUpperArm);
            // FBX axis conventions depend on exporter settings. Derive forward from the shoulders.
            if(Vector3.Dot(right.position-left.position,Vector3.right)<0)
                instance.transform.localRotation=Quaternion.Euler(0,180,0)*instance.transform.localRotation;
            actor.applyRootMotion=false;
            actor.runtimeAnimatorController=BuildController();
            bool face=false;
            foreach(var skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                face|=skin.sharedMesh!=null&&skin.sharedMesh.blendShapeCount>=17;
                skin.sharedMaterials=skin.sharedMaterials.Select(m=>Surface(m.name,atlas,shader)).ToArray();
            }
            if(!face)throw new InvalidDataException("Face blend shapes were lost during FBX import");
            AssetDatabase.SaveAssets();
            PrefabUtility.SaveAsPrefabAsset(root,Prefab,out bool ok);
            if(!ok)throw new IOException("Cannot save "+Prefab);
        } finally {Object.DestroyImmediate(root);}
    }
}
