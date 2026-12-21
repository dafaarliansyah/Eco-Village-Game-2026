using UnityEngine;
using UnityEngine.EventSystems;

public class SeedDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    TreePlantingGame game;
    RectTransform board;
    Transform tray;
    Vector3 home;

    public void Setup(TreePlantingGame owner, RectTransform area)
    {
        game = owner;
        board = area;
        tray = transform.parent;
        home = transform.localPosition;
    }

    public void ResetSeed()
    {
        transform.SetParent(tray, false);
        transform.localPosition = home;
        gameObject.SetActive(true);
    }

    public void OnBeginDrag(PointerEventData e)
    {
        transform.SetParent(board, false);
        OnDrag(e);
    }

    public void OnDrag(PointerEventData e)
    {
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(board, e.position, e.pressEventCamera, out var p))
            transform.localPosition = p;
    }

    public void OnEndDrag(PointerEventData e)
    {
        OnDrag(e);
        if (game.Plant(transform.localPosition)) gameObject.SetActive(false);
        else
        {
            transform.SetParent(tray, false);
            transform.localPosition = home;
        }
    }
}
