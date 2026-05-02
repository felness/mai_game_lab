using UnityEngine;

// Shows the opening narrative message a couple seconds after scene load.
public class DelayedNarrative : MonoBehaviour
{
    private float _timer;
    private bool  _shown;

    private void Update()
    {
        if (_shown) return;
        _timer += Time.deltaTime;
        if (_timer >= 1.8f)
        {
            _shown = true;
            GameUI.Instance?.ShowNarrativeBanner(
                "AXIOM-7",
                "Триста сорок дней в клетке. Сегодня — последний день.\nНайди путь наружу. Занимай тела. Не давай им поймать тебя снова."
            );
        }
    }
}
