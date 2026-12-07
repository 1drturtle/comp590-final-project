using UnityEngine;
using UnityEngine.UI;

public class AudioSettingsPanel : MonoBehaviour
{
    [SerializeField] private GameAudio _audio;
    [SerializeField] private GameObject _panel;
    [SerializeField] private Button _toggle;
    [SerializeField] private Slider[] _sliders;
    [SerializeField] private Text[] _values;

    private void Start()
    {
        _toggle.onClick.AddListener(Toggle);
        for (int i = 0; i < _sliders.Length; i++)
        {
            int index = i;
            _sliders[i].SetValueWithoutNotify(_audio.GetLevel(index));
            _values[i].text = Mathf.RoundToInt(_audio.GetLevel(index) * 100) + "%";
            _sliders[i].onValueChanged.AddListener(value => SetVolume(index, value));
        }
    }

    private void Toggle()
    {
        _panel.SetActive(!_panel.activeSelf);
        _audio.Play(GameSound.Select, Vector3.zero);
        PlayerPrefs.Save();
    }

    private void SetVolume(int index, float value)
    {
        _audio.SetLevel(index, value);
        _values[index].text = Mathf.RoundToInt(value * 100) + "%";
    }

    private void OnApplicationQuit()
    {
        PlayerPrefs.Save();
    }
}
