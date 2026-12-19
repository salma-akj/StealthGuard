using UnityEngine;
using UnityEngine.InputSystem;

// Put on the PLAYER. Press G to throw a bottle: when it hits something it makes a noise,
// and the guards that are close enough turn toward it (distraction).
public class PlayerThrow : MonoBehaviour
{
    [Header("Bottle")]
    [Tooltip("Optional: your own bottle prefab. Empty = a small green capsule is created")]
    public GameObject bottlePrefab;
    public int bottleCount = 3;
    public Key throwKey = Key.G;
    public float cooldown = 0.5f;

    [Header("Throw")]
    public float throwForce = 9f;
    [Range(0f, 1.5f)] public float upwardBias = 0.5f;   // more = higher arc, shorter throw

    [Header("Noise")]
    [Tooltip("Radius (m) of the noise when the bottle hits something")]
    public float noiseRadius = 10f;

    [Header("Sound")]
    [Tooltip("Glass smash clips, one is picked at random when the bottle hits something")]
    public AudioClip[] smashClips;
    [Range(0f, 1f)] public float smashVolume = 1f;

    public int BottlesLeft => bottleCount;

    private float nextThrowTime;

    void Update()
    {
        if (bottleCount <= 0) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && kb[throwKey].wasPressedThisFrame && Time.time >= nextThrowTime)
            Throw();
    }

    private void Throw()
    {
        nextThrowTime = Time.time + cooldown;
        bottleCount--;

        Vector3 origin = transform.position + Vector3.up * 1.4f + transform.forward * 0.5f;
        GameObject bottle = bottlePrefab != null
            ? Instantiate(bottlePrefab, origin, Random.rotation)
            : CreateDefaultBottle(origin);

        Rigidbody body = bottle.GetComponent<Rigidbody>();
        if (body == null) body = bottle.AddComponent<Rigidbody>();

        ThrowableBottle script = bottle.GetComponent<ThrowableBottle>();
        if (script == null) script = bottle.AddComponent<ThrowableBottle>();
        script.noiseRadius = noiseRadius;
        script.smashClips = smashClips;
        script.smashVolume = smashVolume;

        // The bottle must not hit the Spy who throws it
        CharacterController controller = GetComponent<CharacterController>();
        if (controller != null)
        {
            foreach (Collider c in bottle.GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(c, controller);
        }

        Vector3 direction = (transform.forward + Vector3.up * upwardBias).normalized;
        body.AddForce(direction * throwForce, ForceMode.VelocityChange);

        Debug.Log("Bottle thrown, " + bottleCount + " left");
    }

    private GameObject CreateDefaultBottle(Vector3 position)
    {
        GameObject bottle = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        bottle.name = "Bottle";
        bottle.transform.position = position;
        bottle.transform.localScale = new Vector3(0.08f, 0.12f, 0.08f);
        bottle.GetComponent<Renderer>().material.color = new Color(0.2f, 0.75f, 0.35f);

        Rigidbody body = bottle.AddComponent<Rigidbody>();
        body.mass = 0.3f;
        return bottle;
    }
}