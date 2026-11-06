namespace PorfolioMaker;

// Ek waqt mein sirf ek form. Jo form "MainForm" ho, uske band hone par app exit hoti hai.
public class AppNavigator : ApplicationContext
{
    static AppNavigator? instance;

    public AppNavigator(Form first)
    {
        instance = this;
        MainForm = first;
        first.Show();
    }

    public static void GoTo(Form next, Form from)
    {
        if (instance == null)
        {
            next.Show();
            from.Close();
            return;
        }

        instance.MainForm = next;   // pehle naya MainForm banao, taake purana band hone par app exit na ho
        next.Show();
        from.Close();
    }
}