using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(LineRenderer))]
public class Revolver_Controller : MonoBehaviour
{
    [Header("VFX/SFX (opcional)")]
    public Animator revolver_Mesh;
    public AudioSource sFX_Shoot;

    [Header("Disparo (Raycast)")]
    public Transform muzzleTransform;
    [Tooltip("Primera persona: si se asigna (la camara), el raycast sale de aqui y pega donde esta la mira.")]
    public Transform aimOrigin;
    public float range = 100f;
    public float damage = 35f;
    public LayerMask hitMask = ~0;
    public QueryTriggerInteraction triggerMode = QueryTriggerInteraction.Collide;

    [Header("Rate limit")]
    public float shotCooldown = 0.35f;
    public AudioSource sfx_Block;
    float nextShotTime = 0f;

    [Header("Láser (LineRenderer)")]
    public bool laserEnabled = true;
    public Transform hitDot;
    public float laserStartWidth = 0.0025f;
    public float laserEndWidth = 0.0025f;
    public Material laser_Material;

    LineRenderer line;
    static readonly RaycastHit[] _hits = new RaycastHit[1];

    [Header("VFX Pools (2 de cada uno)")]
    public GameObject bloodEffectPrefab;
    public GameObject smokeEffectPrefab;

    private ParticleSystem[] bloodPool;
    private ParticleSystem[] smokePool;
    private int bloodIndex = 0;
    private int smokeIndex = 0;

    public bool isMenu;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.alignment = LineAlignment.View;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.startWidth = laserStartWidth;
        line.endWidth = laserEndWidth;
        line.enabled = laserEnabled;
        if (laser_Material) line.material = laser_Material;
        if (hitDot) hitDot.gameObject.SetActive(laserEnabled);

        line.enabled = false;

        // --- Inicializar pools ---
        bloodPool = new ParticleSystem[2];
        smokePool = new ParticleSystem[2];

        for (int i = 0; i < 2; i++)
        {
            if (bloodEffectPrefab)
            {
                var obj = Instantiate(bloodEffectPrefab);
                obj.SetActive(false);
                bloodPool[i] = obj.GetComponent<ParticleSystem>();
            }
            if (smokeEffectPrefab)
            {
                var obj = Instantiate(smokeEffectPrefab);
                obj.SetActive(false);
                smokePool[i] = obj.GetComponent<ParticleSystem>();
            }
        }
    }

    void Update()
    {
        if (laserEnabled && line && muzzleTransform)
        {
            Vector3 start = muzzleTransform.position;
            Vector3 dir = muzzleTransform.forward;
            Vector3 end = start + dir * range;

            int count = Physics.RaycastNonAlloc(start, dir, _hits, range, hitMask, triggerMode);
            if (count > 0)
            {
                end = _hits[0].point;
                if (hitDot)
                {
                    hitDot.position = end + _hits[0].normal * 0.002f;
                    hitDot.rotation = Quaternion.LookRotation(_hits[0].normal);
                    if (!hitDot.gameObject.activeSelf) hitDot.gameObject.SetActive(true);
                }
            }
            else if (hitDot && hitDot.gameObject.activeSelf)
            {
                hitDot.gameObject.SetActive(false);
            }

            line.SetPosition(0, start);
            line.SetPosition(1, end);
        }
    }

    public void PullTrigger()
    {
        float cd = Mathf.Max(0.01f, shotCooldown);
        if (Time.time < nextShotTime)
        {
            if (sfx_Block && sfx_Block.clip) sfx_Block.PlayOneShot(sfx_Block.clip);
            return;
        }
        nextShotTime = Time.time + cd;

        Shoot();
    }

    void Shoot()
    {
        if (revolver_Mesh) revolver_Mesh.Play("Anim_Revolver_Shoot");
        if (sFX_Shoot && sFX_Shoot.clip) sFX_Shoot.PlayOneShot(sFX_Shoot.clip);
        if (!muzzleTransform) return;

        Transform origin = aimOrigin ? aimOrigin : muzzleTransform;
        Ray ray = new Ray(origin.position, origin.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, range, hitMask, triggerMode))
        {
            var damageable = hit.collider.GetComponentInParent<Zombie_Hitbox>();

            if (damageable != null)
            {
                PlayFX(bloodPool, ref bloodIndex, hit.point, hit.normal);
                damageable.TakeDamage(damage, hit.point, hit.normal);
            }
            else
            {
                PlayFX(smokePool, ref smokeIndex, hit.point, hit.normal);
            }

            if (isMenu)
            {
                if (hit.collider.CompareTag("Ready"))
                {
                    hit.collider.GetComponent<Menu_Ready>().GetReady();
                }
                if (hit.collider.CompareTag("Start"))
                {
                    hit.collider.GetComponent<Menu_Start>().StartGame();
                }
            }
        }
    }

    private void PlayFX(ParticleSystem[] pool, ref int index, Vector3 pos, Vector3 normal, Transform parent = null)
    {
        if (pool == null || pool.Length == 0) return;

        ParticleSystem ps = pool[index];
        index = (index + 1) % pool.Length;

        if (ps == null) return;

        ps.transform.SetParent(parent ? parent : null);
        ps.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(normal));
        ps.gameObject.SetActive(true);
        ps.Clear();
        ps.Play();
    }

    public void SetLaserEnabled(bool on)
    {
        laserEnabled = on;
        if (line) line.enabled = on;
        if (hitDot) hitDot.gameObject.SetActive(on);
    }
}
