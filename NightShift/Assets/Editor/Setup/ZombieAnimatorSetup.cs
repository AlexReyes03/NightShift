using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Ajusta el Animator de los zombies (rúbrica: transiciones correctas entre animaciones).
//  - Quieto y caminar con transiciones cortas de 0.2 s (antes tardaban más de 2 s en mezclar).
//  - Caminar regresa a quieto cuando Speed baja (antes seguía caminando en su lugar).
//  - Ataque con la etiqueta "Attack" y regreso a quieto al terminar el golpe.
//  - Parámetro MoveSpeed: acelera el clip de caminar para que el corredor no patine.
// Idempotente: el conversor lo llama cada vez.
public static class ZombieAnimatorSetup
{
    const string Path = "Assets/Animations/Zombie/AC_Zombie_1.controller";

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

        // Toda transición dura 0.2 s reales: el ataque y la muerte deben verse de inmediato.
        foreach (var t in sm.states.SelectMany(s => s.state.transitions).Concat(sm.anyStateTransitions))
        {
            t.hasFixedDuration = true;
            t.duration = 0.2f;
        }

        EditorUtility.SetDirty(ac);
        AssetDatabase.SaveAssets();
    }
}
