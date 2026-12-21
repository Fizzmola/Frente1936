using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// P0-09: gira un recurso importado sobre su pivote durante Play, para ver en el clip dónde está.
    /// Solo se usa en la escena de prueba de Assets/Pruebas; el juego no lo añade.
    /// </summary>
    public sealed class GiroPivote : MonoBehaviour
    {
        public float GradosPorSegundo = 45f;

        private void Update()
        {
            transform.rotation = Quaternion.Euler(0f, Time.time * GradosPorSegundo, 0f);
        }
    }
}
