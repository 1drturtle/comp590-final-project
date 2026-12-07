using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ScryingCameraController : MonoBehaviour
{
    [Serializable]
    public class Room
    {
        public string roomName;
        public Transform[] viewpoints;
    }

    public Camera pcCamera;
    public Room[] rooms;
    public Button[] viewpointButtons;
    public Text selectionLabel;
    public Text helpLabel;

    private int roomIndex;
    private int viewpointIndex;
    public int SelectedRoomIndex => roomIndex;
    public event Action<int> RoomSelected;

    private void Start()
    {
        for (int i = 0; i < viewpointButtons.Length; i++)
        {
            int index = i;
            viewpointButtons[i].onClick.AddListener(() => SelectViewpoint(index));
        }
        helpLabel.text = "A / D: viewpoints    Q / E: rooms";
        SelectRoom(0);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.aKey.wasPressedThisFrame)
        {
            CycleViewpoint(-1);
        }

        if (keyboard.dKey.wasPressedThisFrame)
        {
            CycleViewpoint(1);
        }

        if (keyboard.qKey.wasPressedThisFrame)
        {
            CycleRoom(-1);
        }

        if (keyboard.eKey.wasPressedThisFrame)
        {
            CycleRoom(1);
        }
    }

    public void SelectRoom(int index)
    {
        if (index < 0 || index >= rooms.Length)
        {
            return;
        }

        roomIndex = index;
        SelectViewpoint(0);
        RoomSelected?.Invoke(index);
    }

    public void SelectViewpoint(int index)
    {
        var room = rooms[roomIndex];

        if (index < 0 || index >= room.viewpoints.Length)
        {
            return;
        }

        bool changed = viewpointIndex != index || pcCamera.transform.position != room.viewpoints[index].position;
        viewpointIndex = index;
        if (changed && Time.timeSinceLevelLoad > 0.5f)
        {
            GameplaySoundSignals.Emit(GameSound.ViewChange, Vector3.zero);
        }
        var view = room.viewpoints[index];
        pcCamera.transform.SetPositionAndRotation(view.position, view.rotation);
        selectionLabel.text = room.roomName;

        for (int i = 0; i < viewpointButtons.Length; i++)
        {
            var button = viewpointButtons[i];
            bool available = i < room.viewpoints.Length;

            button.gameObject.SetActive(available);

            if (available)
            {
                bool selected = i == viewpointIndex;
                var label = button.GetComponentInChildren<Text>();
                label.text = room.viewpoints[i].name;
                label.fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;

                button.transition = Selectable.Transition.None;
                button.image.color = selected
                    ? new Color(0.55f, 0.35f, 0.68f)
                    : new Color(0.18f, 0.12f, 0.23f);
            }
        }
    }

    private void CycleRoom(int direction)
    {
        int index = (roomIndex + direction + rooms.Length) % rooms.Length;
        SelectRoom(index);
    }

    private void CycleViewpoint(int direction)
    {
        int count = rooms[roomIndex].viewpoints.Length;
        int index = (viewpointIndex + direction + count) % count;
        SelectViewpoint(index);
    }
}
