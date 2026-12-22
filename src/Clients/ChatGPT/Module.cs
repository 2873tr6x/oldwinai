namespace OldWinAI.Clients.ChatGPT;

internal static class Module
{
    internal static ClientSpec Describe() =>
        new("codex", "ChatGPT (Codex)", @"C:\ai_client\Codex", "openai.svg",
            new StoreSource("9PLM9XGG6VKS", "OpenAI.Codex", "CN=50BDFD77-8903-4850-9FFE-6E8522F64D5B"));
}
