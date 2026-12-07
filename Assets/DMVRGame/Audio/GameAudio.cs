using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

[DefaultExecutionOrder(-200)]
public class GameAudio : MonoBehaviour
{
    [SerializeField] private AudioCue[] _cues;
    [SerializeField] private AudioSource[] _voices;
    [SerializeField] private AudioSource[] _loops;
    // Optional until a mixer is authored in the Audio Mixer window.
    [SerializeField] private AudioMixerGroup[] _groups = new AudioMixerGroup[5];
    private readonly Dictionary<GameSound, AudioCue> _catalog = new Dictionary<GameSound, AudioCue>();
    private readonly Dictionary<GameSound, float> _nextAllowed = new Dictionary<GameSound, float>();
    private readonly Dictionary<GameSound, int> _lastClip = new Dictionary<GameSound, int>();
    private AudioCue[] _voiceCues;
    private AudioCue[] _loopCues;
    private Transform[] _owners;
    private float[] _loopGains;
    private float[] _targets;
    private readonly float[] _levels = new float[6];
    public int PlayedCount { get; private set; }
    public int ActiveLoopCount
    {
        get
        {
            int count = 0;
            foreach (var source in _loops)
            {
                if (source.isPlaying) { count++; }
            }
            return count;
        }
    }

    private void Awake()
    {
        foreach (var cue in _cues)
        {
            _catalog.Add(cue.Id, cue);
        }
        _voiceCues = new AudioCue[_voices.Length];
        _loopCues = new AudioCue[_loops.Length];
        _owners = new Transform[_loops.Length];
        _loopGains = new float[_loops.Length];
        _targets = new float[_loops.Length];
        for (int i = 0; i < _levels.Length; i++)
        {
            _levels[i] = Mathf.Clamp01(PlayerPrefs.GetFloat("DMVR.Audio." + i, i == 0 ? 0.8f : 1));
        }
    }

    private void OnEnable()
    {
        GameplaySoundSignals.Emitted += Play;
        GameplaySoundSignals.LoopStarted += StartOwnedLoop;
        GameplaySoundSignals.LoopsStopped += StopOwnedLoops;
    }

    private void OnDisable()
    {
        GameplaySoundSignals.Emitted -= Play;
        GameplaySoundSignals.LoopStarted -= StartOwnedLoop;
        GameplaySoundSignals.LoopsStopped -= StopOwnedLoops;
        StopAll();
    }

    public float GetLevel(int index) => _levels[index];

    public void SetLevel(int index, float value)
    {
        _levels[index] = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("DMVR.Audio." + index, _levels[index]);
    }

    private float Gain(AudioCue cue)
    {
        int control = cue.Category == SoundCategory.Foley ? 1
            : cue.Category == SoundCategory.Effects ? 1
            : cue.Category == SoundCategory.UI ? 2
            : cue.Category == SoundCategory.Ambience ? 3 : 4;
        return cue.Volume * _levels[0] * _levels[control];
    }

    private void Configure(AudioSource source, AudioCue cue)
    {
        int previous = _lastClip.TryGetValue(cue.Id, out int last) ? last : -1;
        int choice = Random.Range(0, cue.Clips.Length);
        if (cue.Clips.Length > 1 && choice == previous)
        {
            choice = (choice + 1) % cue.Clips.Length;
        }
        _lastClip[cue.Id] = choice;
        source.clip = cue.Clips[choice];
        source.pitch = Random.Range(cue.Pitch.x, cue.Pitch.y);
        source.spatialBlend = cue.Spatial ? 1 : 0;
        source.minDistance = cue.MinimumDistance;
        source.maxDistance = cue.MaximumDistance;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.dopplerLevel = 0;
        source.priority = cue.Priority;
        source.outputAudioMixerGroup = _groups[(int)cue.Category];
        source.volume = Gain(cue);
    }

    public void Play(GameSound sound, Vector3 position)
    {
        var cue = _catalog[sound];
        if (_nextAllowed.TryGetValue(sound, out float next) && Time.unscaledTime < next)
        {
            return;
        }
        int slot = -1;
        for (int i = 0; i < _voices.Length; i++)
        {
            if (!_voices[i].isPlaying)
            {
                slot = i;
                break;
            }
            if (_voices[i].priority > cue.Priority && (slot < 0 || _voices[i].priority > _voices[slot].priority))
            {
                slot = i;
            }
        }
        if (slot < 0)
        {
            return;
        }
        var source = _voices[slot];
        source.Stop();
        source.transform.position = position;
        Configure(source, cue);
        source.loop = false;
        _voiceCues[slot] = cue;
        source.Play();
        _nextAllowed[sound] = Time.unscaledTime + cue.RetriggerInterval;
        PlayedCount++;
    }

    private void StartOwnedLoop(GameSound sound, Transform owner)
    {
        SetLoop(sound, owner, 1);
    }

    public void SetLoop(GameSound sound, Transform owner, float gain)
    {
        int slot = -1;
        for (int i = 0; i < _loops.Length; i++)
        {
            if (_loopCues[i] != null && _loopCues[i].Id == sound && _owners[i] == owner)
            {
                _targets[i] = gain;
                return;
            }
            if (_loopCues[i] == null) { slot = i; }
        }
        if (gain <= 0 || slot < 0)
        {
            return;
        }
        var cue = _catalog[sound];
        _loopCues[slot] = cue;
        _owners[slot] = owner;
        _targets[slot] = gain;
        _loopGains[slot] = 0;
        Configure(_loops[slot], cue);
        _loops[slot].transform.position = owner.position;
        _loops[slot].volume = 0;
        _loops[slot].loop = true;
        _loops[slot].Play();
    }

    public void StopOwnedLoops(Transform owner)
    {
        for (int i = 0; i < _loops.Length; i++)
        {
            if (_owners[i] == owner) { StopLoop(i); }
        }
    }

    private void StopLoop(int slot)
    {
        _loops[slot].Stop();
        _loopCues[slot] = null;
        _owners[slot] = null;
        _targets[slot] = 0;
        _loopGains[slot] = 0;
    }

    public void StopAll()
    {
        foreach (var source in _voices) { source.Stop(); }
        for (int i = 0; i < _loops.Length; i++) { StopLoop(i); }
        _nextAllowed.Clear();
    }

    private void Update()
    {
        for (int i = 0; i < _voices.Length; i++)
        {
            if (_voices[i].isPlaying) { _voices[i].volume = Gain(_voiceCues[i]); }
        }
        for (int i = 0; i < _loops.Length; i++)
        {
            if (_loopCues[i] == null) { continue; }
            // Owners are transient gameplay objects; destruction is a normal lifecycle event.
            if (_owners[i] == null || !_owners[i].gameObject.activeInHierarchy)
            {
                StopLoop(i);
                continue;
            }
            _loopGains[i] = Mathf.MoveTowards(_loopGains[i], _targets[i], Time.unscaledDeltaTime);
            if (_targets[i] == 0 && _loopGains[i] == 0)
            {
                StopLoop(i);
                continue;
            }
            _loops[i].transform.position = _owners[i].position;
            _loops[i].volume = Gain(_loopCues[i]) * _loopGains[i];
        }
    }
}
