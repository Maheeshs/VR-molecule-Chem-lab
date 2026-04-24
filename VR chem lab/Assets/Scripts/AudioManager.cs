using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;
    public AudioClip bondSuccess;
    public AudioClip bondFail;
    private AudioSource source;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        source = GetComponent<AudioSource>();
    }

    public void PlayBondSound() => source.PlayOneShot(bondSuccess);
    public void PlayErrorSound() => source.PlayOneShot(bondFail);
}
