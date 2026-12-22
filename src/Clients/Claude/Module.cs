namespace OldWinAI.Clients.Claude;

internal static class Module
{
    internal static ClientSpec Describe() =>
        new("claude", "Claude", @"C:\ai_client\Claude", "claude-color.svg",
            new StoreSource("9P6K58THS811", "AnthropicPBC.Claude", "CN=0ED83B57-1FA9-465C-98F8-41F190D0DF7F"));
}
