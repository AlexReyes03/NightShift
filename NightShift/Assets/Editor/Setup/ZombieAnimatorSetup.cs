using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Ajusta el Animator de los zombies (rúbrica: transiciones correctas entre animaciones).
//  - Quieto y caminar con transiciones cortas de 0.2 s (antes tardaban más de 2 s en mezclar).
//  - Caminar regresa a quieto cuando Speed baja (antes seguía caminando en su lugar).
//  - Ataque con la etiqueta "Attack" y regreso a quieto al terminar el golpe.
//  - Parámetro MoveSpeed: ajusta la cadencia de caminar y correr a la velocidad real para no patinar.
//  - Carrera propia para corredores y embestidas del tanque, y estados propios del jefe.
// Idempotente: el conversor lo llama cada vez.
public static class ZombieAnimatorSetup
{
    const string Path = "Assets/Animations/Zombie/AC_Zombie_1.controller";

    [MenuItem("Night Shift/Aplicar animaciones de zombie y jefe")]
    public static void Apply()
    {
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Path);
        if (!ac) { Debug.LogWarning("[ZombieAnimatorSetup] No se encontró " + Path); return; }

        if (ac.parameters.All(p => p.name != "MoveSpeed"))
        {
            ac.AddParameter(new AnimatorControllerParameter { name = "MoveSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
        }

        var sm = ac.layers[0].stateMachine;
        AnimatorState Find(string part) => sm.states.Select(s => s.state)
            .FirstOrDefault(s => s.motion && s.motion.name.Contains(part));
        var idle = Find("Idle");
        var walk = Find("Walking_1");
        var attack = Find("Attack_1");
        if (!idle || !walk || !attack) { Debug.LogWarning("[ZombieAnimatorSetup] Faltan estados"); return; }

        walk.speedParameter = "MoveSpeed";
        walk.speedParameterActive = true;
        attack.tag = "Attack";

        foreach (var t in idle.transitions.Where(t => t.destinationState == walk)) { t.duration = 0.2f; t.hasExitTime = false; }

        // Caminar → quieto al detenerse (además del trigger Idle que ya existía).
        foreach (var t in walk.transitions.Where(t => t.destinationState == idle)) t.duration = 0.2f;
        if (!walk.transitions.Any(t => t.destinationState == idle && t.conditions.Any(c => c.parameter == "Speed")))
        {
            var t = walk.AddTransition(idle);
            t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            t.hasExitTime = false;
            t.duration = 0.2f;
        }

        // Ataque → quieto cuando termina el golpe (el clip dura 4.6 s; el daño se aplica a 0.8 s, cuando la mano conecta).
        foreach (var t in attack.transitions.Where(t => t.destinationState == idle)) t.duration = 0.2f;
        if (!attack.transitions.Any(t => t.destinationState == idle && t.conditions.Any(c => c.parameter == "Speed")))
        {
            var t = attack.AddTransition(idle);
            t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            t.hasExitTime = true;
            t.exitTime = 0.35f;
            t.duration = 0.2f;
        }

        AddRun(ac, sm, walk, idle);
        AddBossStates(sm, idle);

        // Toda transición dura 0.2 s reales: el ataque y la muerte deben verse de inmediato.
        foreach (var t in sm.states.SelectMany(s => s.state.transitions).Concat(sm.anyStateTransitions))
        {
            t.hasFixedDuration = true;
            t.duration = 0.2f;
        }

        EditorUtility.SetDirty(ac);
        AssetDatabase.SaveAssets();
    }

    const string Dir = "Assets/Animations/Zombie/";

    // Sobre un ciclo de caminar: zancada y braceo amplios y el torso hacia adelante.
    static AnimationClip BuildGait(string name, float stride, float lean)
    {
        var src = AssetDatabase.LoadAssetAtPath<AnimationClip>(Dir + "Anim_Zombie_Walking_2.anim");
        var clip = new AnimationClip { name = name, frameRate = src.frameRate };
        foreach (var b in AnimationUtility.GetCurveBindings(src))
        {
            var curve = AnimationUtility.GetEditorCurve(src, b);
            string m = b.propertyName;
            float gain = 1f, offset = 0f;
            if (m.Contains("Upper Leg Front-Back")) gain = stride;
            else if (m.Contains("Lower Leg Stretch")) { gain = stride; offset = -0.12f * lean; }
            else if (m.Contains("Arm Front-Back")) gain = stride;
            else if (m.Contains("Forearm Stretch")) { gain = 1.2f; offset = -0.35f; }
            else if (m == "Spine Front-Back") offset = 0.45f * lean;
            else if (m == "Chest Front-Back" || m == "UpperChest Front-Back") offset = 0.35f * lean;
            else if (m.Contains("Head Nod") || m.Contains("Neck Nod")) offset = -0.25f * lean;
            if (gain != 1f || offset != 0f)
            {
                float mean = curve.keys.Average(k => k.value);
                var keys = curve.keys;
                for (int i = 0; i < keys.Length; i++)
                {
                    keys[i].value = mean + (keys[i].value - mean) * gain + offset;
                    keys[i].inTangent *= gain;
                    keys[i].outTangent *= gain;
                }
                curve.keys = keys;
            }
            AnimationUtility.SetEditorCurve(clip, b, curve);
        }
        var settings = AnimationUtility.GetAnimationClipSettings(src);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string path = Dir + name + ".anim";
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing) { EditorUtility.CopySerialized(clip, existing); return existing; }
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    static AnimatorState Ensure(AnimatorStateMachine sm, string name, Motion motion, float speed)
    {
        var state = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == name) ?? sm.AddState(name);
        state.motion = motion;
        state.speed = speed;
        return state;
    }

    static void AddRun(AnimatorController ac, AnimatorStateMachine sm, AnimatorState walk, AnimatorState idle)
    {
        var run = Ensure(sm, "Anim_Zombie_Run", BuildGait("Anim_Zombie_Run", 1.6f, 1f), 1f);
        run.speedParameter = "MoveSpeed";
        run.speedParameterActive = true;
        run.transitions = new AnimatorStateTransition[0];
        foreach (var t in walk.transitions.Where(t => t.destinationState == run).ToArray()) walk.RemoveTransition(t);

        // Lo que interrumpe el caminar (ataque, muerte, quieto) también interrumpe la carrera.
        foreach (var t in walk.transitions)
        {
            var copy = run.AddTransition(t.destinationState);
            copy.hasExitTime = false;
            foreach (var c in t.conditions) copy.AddCondition(c.mode, c.threshold, c.parameter);
        }
        var up = walk.AddTransition(run);
        up.AddCondition(AnimatorConditionMode.Greater, 4.2f, "Speed");
        up.hasExitTime = false;
        var down = run.AddTransition(walk);
        down.AddCondition(AnimatorConditionMode.Less, 3.8f, "Speed");
        down.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        down.hasExitTime = false;
    }

    // BossController entra a estos estados con CrossFade; solo necesitan poder salir a morir o a quieto.
    static void AddBossStates(AnimatorStateMachine sm, AnimatorState idle)
    {
        var death = sm.states.Select(s => s.state).First(s => s.motion && s.motion.name.Contains("Death"));
        var charge = Ensure(sm, "Boss_Embestida", BuildGait("Anim_Boss_Embestida", 1.8f, 1.3f), 2.4f);
        var stun = Ensure(sm, "Boss_Aturdido", AssetDatabase.LoadAssetAtPath<AnimationClip>(Dir + "Anim_Zombie_Agonizing_1.anim"), 1f);
        var slam = Ensure(sm, "Boss_Golpe", AssetDatabase.LoadAssetAtPath<AnimationClip>(Dir + "Anim_Zombie_Attack_2.anim"), 1.6f); // el golpe llega a los 0.8 s, cuando BossController aplica el daño
        foreach (var state in new[] { charge, stun, slam })
        {
            state.transitions = new AnimatorStateTransition[0];
            state.AddTransition(death).AddCondition(AnimatorConditionMode.If, 0f, "Die");
            state.AddTransition(idle).AddCondition(AnimatorConditionMode.If, 0f, "Idle");
            foreach (var t in state.transitions) t.hasExitTime = false;
        }
    }
}
