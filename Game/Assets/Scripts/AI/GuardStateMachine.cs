
public class GuardStateMachine
{
    private IState currentState;

    public void ChangeState(IState newState)
    {
        if (currentState != null)
        {
            currentState.Exit();
        }

        currentState = newState;

        if (currentState != null)
        {
            currentState.Enter();
        }
    }

    public void Tick()
    {
        if (currentState != null)
        {
            currentState.Tick();
        }
    }
}
