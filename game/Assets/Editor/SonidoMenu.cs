using Frente.Game;
using UnityEditor;
using UnityEngine;

namespace Frente.Editor
{
    /// <summary>Comprobación rápida del sonido: qué ha sonado y cuántas veces, cada 10 s, en la consola.</summary>
    public static class SonidoMenu
    {
        [MenuItem("Frente 1936/Sonido/Registrar emisores en la consola (activar o quitar)")]
        public static void Alternar()
        {
            BattleAudio.Trace = PlayerPrefs.GetInt(BattleAudio.TraceKey, 0) == 0;
            PlayerPrefs.SetInt(BattleAudio.TraceKey, BattleAudio.Trace ? 1 : 0);
            Debug.Log("[Sonido] Registro " + (BattleAudio.Trace ? "activado" : "quitado"));
        }
    }
}
