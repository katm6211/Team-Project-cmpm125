using UnityEngine;

public class Lock : MonoBehaviour
{

public GameObject door;
    public void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Key"))
        {
            Destroy(other.gameObject);
            GetComponent<ParticleSystem>().Play();
            Destroy(door);
        }
    }
}
