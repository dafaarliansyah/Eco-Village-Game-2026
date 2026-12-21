using UnityEngine;
using UnityEngine.EventSystems;

public class WaterDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    TreePlantingGame game;
    Vector3 home;
    PointerEventData pointer;

    public void Setup(TreePlantingGame owner)
    {
        game = owner;
        home = transform.localPosition;
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (pointer != null || !game.waterButton.IsInteractable() || game.infoPanel.activeSelf) return;
        pointer = e;
        OnDrag(e);
    }

    public void OnDrag(PointerEventData e)
    {
        if (pointer != e) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform.parent,
            e.position, e.pressEventCamera, out var point)) transform.localPosition = point;
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (pointer != e) return;
        ResetIcon();
        game.WaterAt(e.position, e.pressEventCamera);
    }

    void OnDisable() => ResetIcon();

    void ResetIcon()
    {
        if (pointer == null) return;
        transform.localPosition = home;
        pointer = null;
    }
}
