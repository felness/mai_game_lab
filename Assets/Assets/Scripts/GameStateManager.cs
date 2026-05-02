using UnityEngine;
using UnityEngine.SceneManagement;

public class GameStateManager : MonoBehaviour
{
    private static GameStateManager s_instance;
    public static GameStateManager Instance
    {
        get
        {
            if (s_instance == null)
            {
                s_instance = Object.FindFirstObjectByType<GameStateManager>();
                if (s_instance == null)
                    s_instance = new GameObject("[GameStateManager]").AddComponent<GameStateManager>();
            }
            return s_instance;
        }
    }

    public enum State { MainMenu, Playing, GameOver, Escaped }

    public State  CurrentState  { get; private set; } = State.MainMenu;
    public string GameOverReason { get; private set; }
    public float  PlayTime      { get; private set; }
    public int    BodiesUsed    { get; private set; }
    public int    Score         { get; private set; }
    public string ScoreRating   { get; private set; }

    private void Awake()
    {
        if (s_instance != null && s_instance != this) { Destroy(gameObject); return; }
        s_instance = this;
        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (CurrentState == State.Playing)
            PlayTime += Time.deltaTime;

        // Menus and end screens require a visible/unlocked cursor for OnGUI buttons.
        bool gameplay = CurrentState == State.Playing;
        Cursor.lockState = gameplay ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !gameplay;
    }

    public void StartGame()
    {
        if (CurrentState != State.MainMenu) return;
        CurrentState = State.Playing;
        Time.timeScale = 1f;
    }

    public void RegisterBodyUsed() => BodiesUsed++;

    public void TriggerGameOver(string reason)
    {
        if (CurrentState != State.Playing) return;
        CurrentState = State.GameOver;
        GameOverReason = reason;
        Time.timeScale = 0.18f;
    }

    public void TriggerEscape()
    {
        if (CurrentState != State.Playing) return;
        CurrentState = State.Escaped;
        Score       = CalculateScore();
        ScoreRating = GetRating(Score);
        Time.timeScale = 0.2f;
    }

    private int CalculateScore()
    {
        int timeBonus   = Mathf.Max(0, 1000 - (int)PlayTime * 3);
        int bodyPenalty = BodiesUsed * 80;
        float alert     = AggressionSystem.Instance?.GlobalAlert ?? 0f;
        int alertBonus  = (int)((1f - alert) * 300f);
        return Mathf.Max(0, timeBonus - bodyPenalty + alertBonus + 500);
    }

    private string GetRating(int score)
    {
        if (score >= 1200) return "S — Идеальный паразит";
        if (score >= 900)  return "A — Незамеченный";
        if (score >= 600)  return "B — Осторожный";
        if (score >= 300)  return "C — Шумный";
        return "D — Мясорубка";
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnDestroy() { if (s_instance == this) s_instance = null; }
}
