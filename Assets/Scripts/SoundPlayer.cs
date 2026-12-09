using UnityEngine;

// Plays a sound at a spot in the world, without the object needing its own Audio Source.
// Used for gunshots and raptor sounds.
public static class SoundPlayer
{
    // Picks one clip at random from the list and plays it at the given position.
    // minDistance: how far away the sound stays at full volume before it starts to fade.
    public static void PlayAt(AudioClip[] clips, Vector3 position, float minDistance = 10f)
    {
        if (clips == null || clips.Length == 0)
        {
            return;
        }
        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clip == null)
        {
            return;
        }

        // A temporary object holds the sound and removes itself once the clip is done.
        GameObject temp = new GameObject("Sound " + clip.name);
        temp.transform.position = position;
        AudioSource source = temp.AddComponent<AudioSource>();
        source.clip = clip;
        source.spatialBlend = 1f;          // 3D, so the player can tell which way it came from
        source.minDistance = minDistance;
        source.maxDistance = 100f;
        source.Play();
        Object.Destroy(temp, clip.length + 0.1f);
    }
}
