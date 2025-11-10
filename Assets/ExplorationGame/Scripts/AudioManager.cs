using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AudioManager : MonoBehaviour
{
    public List<NamedSound> sounds;

    public NamedSound buttonSound;
    
    [Header("AudioClips")]
    public Sound bombSound;

    void Start()
    {
        if (Gears.gameManager.audioManager == null || Gears.gameManager.audioManager == this)
            Gears.gameManager.audioManager = this;
        else
        {
            Destroy(Gears.gameManager.audioManager.gameObject);
            Gears.gameManager.audioManager = this;
        }

        sounds.Add(buttonSound);
        
        foreach (var sound in sounds)
        {
            sound.audioSource = gameObject.AddComponent<AudioSource>();

            sound.audioSource.clip = sound.clip;
            sound.audioSource.volume = sound.volume;
            sound.audioSource.pitch = sound.pitch;
            sound.audioSource.loop = sound.loop;
        }
        
        AddButtonSounds();
    }

    void Update()
    {
        
    }

    public void PlaySound(string soundName, string[] stopSounds = null, float volumeMulti = 1f)
    {
        //Debug.Log("Try playing : " + soundName);
        
        if (volumeMulti <= 0)
            return;

        var currentSounds = sounds.FindAll(s => s.soundName == soundName);

        for (int i = 0; i < currentSounds.Count; i++)
        {
            //Debug.Log("PlaySound : " + soundName + " nbr : " + i);
            currentSounds[i].audioSource.volume *= volumeMulti;
            currentSounds[i].audioSource.Play();
            currentSounds[i].audioSource.volume /= volumeMulti;
        }

        if (stopSounds == null)
            return;
        
        foreach (var sound in sounds.FindAll(s => Array.Find(stopSounds, s1 => s1 == s.soundName) != null)) 
            sound.audioSource.Stop();
    }

    public void AddButtonSounds()
    {
        if (buttonSound.clip == null)
            return;
        
        var canvasObject = Gears.GetAllChilds(Gears.gameManager.canvas?.gameObject);

        foreach (var t in canvasObject)
        {
            if (t.name.Contains("Button") && t.TryGetComponent(out Button button))
                button.onClick.AddListener(buttonSound.audioSource.Play);
        }
    }
    
    public void SetGlobalVolume(float volume, bool save = true)
    {
        AudioListener.volume = volume;
        
        if (save) 
            Gears.gameManager.ChangeSaveData(d => d.volume = volume);
    }

    public static void InstantiateAudioSource(Vector3 position, Sound sound)
    {
        var audio = Instantiate(Gears.gears.audioSourcePrefab, position, Quaternion.identity);
        Destroy(audio.gameObject, sound.clip.length);
        PutSoundInAudioClip(audio, sound);
        audio.Play();
    }

    public static void PutSoundInAudioClip(AudioSource audioSource, Sound sound)
    {
        audioSource.clip = sound.clip;
        audioSource.volume = sound.volume;
        audioSource.pitch = sound.pitch;
        audioSource.loop = sound.loop;
    }
}

[Serializable]
public class Sound
{
    public AudioClip clip;

    [Range(0, 1)] public float volume;
    [Range(0.1f, 1f)] public float pitch;

    public bool loop;
}

[Serializable]
public class NamedSound : Sound
{
    public string soundName;
    
    [HideInInspector] public AudioSource audioSource;

    public NamedSound(Sound s, string name)
    {
        soundName = name;
        clip = s.clip;
        volume = s.volume;
        pitch = s.pitch;
        loop = s.loop;
    }
}
