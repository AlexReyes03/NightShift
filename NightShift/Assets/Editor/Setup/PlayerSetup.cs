using UnityEngine.SceneManagement;

// CONTRATO: el conversor (NightShiftFPSConverter.Polish) llama Apply en Nivel_Start (isMenu = true)
// y en cada nivel jugable (isMenu = false) con la escena ya abierta. Debe poder correrse varias veces
// sin duplicar nada. No guarda la escena (lo hace el conversor).
public static class PlayerSetup
{
    public static void Apply(Scene scene, bool isMenu) { }
}
