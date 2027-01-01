using UnityEngine;
using UnityEngine.EventSystems;

namespace Changbyeon
{
    /// <summary>마우스를 올리거나 방향키로 옮기면 그 줄을 선택합니다.</summary>
    public class TitleMenuItem : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        [SerializeField] TitleMenu menu;
        [SerializeField] int index;

        public void OnPointerEnter(PointerEventData e) => EventSystem.current.SetSelectedGameObject(gameObject);
        public void OnSelect(BaseEventData e) => menu.Highlight(index);
    }
}
