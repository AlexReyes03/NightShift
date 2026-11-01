using UnityEngine;

// Ayudas visuales para objetos recogibles e interactuables (las usan el juego y el Setup del editor):
// teñir con MaterialPropertyBlock (sin crear materiales nuevos), crear primitivas de respaldo,
// agregar una luz y ajustar el tamaño de un modelo.
public static class PickupVisuals
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");   // URP Lit
    static readonly int ColorId = Shader.PropertyToID("_Color");           // shaders clásicos
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    // Cambia el color de un renderer sin tocar su material compartido.
    public static void Tint(Renderer renderer, Color color, bool emissive = false)
    {
        if (!renderer) return;
        var block = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(block);
        block.SetColor(BaseColorId, color);
        block.SetColor(ColorId, color);
        if (emissive) block.SetColor(EmissionId, color * 2f);
        renderer.SetPropertyBlock(block);
    }

    public static void Tint(GameObject root, Color color)
    {
        foreach (var r in root.GetComponentsInChildren<Renderer>(true)) Tint(r, color);
    }

    // Primitiva sin collider (solo visual) como hija de parent.
    public static GameObject CreatePrimitive(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(type);
        var col = go.GetComponent<Collider>();
        if (col) Object.DestroyImmediate(col);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        Tint(go.GetComponent<Renderer>(), color);
        return go;
    }

    // Luz puntual pequeña para que el objeto se vea en la oscuridad.
    public static Light AddGlow(Transform parent, Color color, float range = 2.5f, float intensity = 1.5f)
    {
        var go = new GameObject("Luz");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.up * 0.3f;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = range;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
        return light;
    }

    // Crea el hijo "Visual" que gira y flota (a 0.4 m del suelo) con una luz del color indicado.
    // Si hay prefab (modelo Synty) lo instancia adentro con el tamaño pedido; si no, el hijo queda vacío
    // y quien llama agrega sus primitivas. Se usa en tiempo de juego (Start), así los colores no se pierden.
    public static Transform BuildFloating(Transform root, GameObject prefab, float size, Color glow)
    {
        var visual = new GameObject("Visual").transform;
        visual.SetParent(root, false);
        visual.localPosition = Vector3.up * 0.4f;

        if (prefab)
        {
            var model = Object.Instantiate(prefab, visual);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            // Solo visual: sus colliders estorbarían al jugador y al trigger del objeto.
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            FitToSize(model.transform, size, visual.position);
        }

        visual.gameObject.AddComponent<PickupSpinner>();
        AddGlow(root, glow);
        return visual;
    }

    // Escala un modelo para que su lado más grande mida "size" metros y lo centra en "center".
    public static void FitToSize(Transform model, float size, Vector3 center)
    {
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        float largest = Mathf.Max(b.size.x, b.size.y, b.size.z);
        if (largest < 0.0001f) return;

        float k = size / largest;
        Vector3 pivotToCenter = b.center - model.position;
        model.localScale *= k;
        model.position = center - pivotToCenter * k;
    }

    // Caja que envuelve todos los renderers (en espacio local de root). Sirve para poner un BoxCollider.
    public static Bounds LocalBounds(Transform root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        var b = new Bounds(Vector3.zero, Vector3.zero);
        bool first = true;
        foreach (var r in renderers)
        {
            if (r is ParticleSystemRenderer) continue;
            Bounds wb = r.bounds;
            // Las 8 esquinas de la caja del mundo, pasadas a local.
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = wb.center + Vector3.Scale(wb.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 local = root.InverseTransformPoint(corner);
                if (first) { b = new Bounds(local, Vector3.zero); first = false; }
                else b.Encapsulate(local);
            }
        }
        return b;
    }
}
