using System;
using System.Threading;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

namespace BancoAndino.EditorTools
{
    /// <summary>
    /// Instala los paquetes oficiales de Unity que necesita el proyecto
    /// (glTFast para importar los personajes .glb). Uso en modo batch:
    /// -executeMethod BancoAndino.EditorTools.ConfiguracionPaquetes.InstalarBatch
    /// </summary>
    public static class ConfiguracionPaquetes
    {
        static readonly string[] Paquetes = { "com.unity.cloud.gltfast" };

        [MenuItem("Banco Andino/0. Instalar paquetes requeridos", priority = 0)]
        public static void Instalar()
        {
            foreach (var p in Paquetes)
            {
                var req = Client.Add(p);
                var limite = DateTime.Now.AddMinutes(8);
                while (!req.IsCompleted && DateTime.Now < limite) Thread.Sleep(200);
                if (req.Status == StatusCode.Success)
                    Debug.Log($"[BancoAndino] Paquete instalado: {req.Result.name}@{req.Result.version}");
                else
                    Debug.LogError($"[BancoAndino] No se pudo instalar {p}: {req.Error?.message ?? "tiempo agotado"}");
            }
        }

        public static void InstalarBatch()
        {
            try { Instalar(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
