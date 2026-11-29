namespace MCPForUnity.Editor.Constants
{
    /// <summary>Canonical user-facing product identity strings.</summary>
    public static class ProductInfo
    {
        public const string ProductName = "Unity MCP Light";
        /// <summary>Server key written into MCP client configs (Claude Code, Codex, Cursor, ...).</summary>
        public const string McpServerName = "unity-mcp-light";
        /// <summary>Default uvx --from source for the Python server: the matching server revision.</summary>
        public const string ServerPackageSource = "git+https://github.com/Talhasarac/unity-mcp-light@a3eaacac22a02c1ef9e97a1a237e01333f031fe4#subdirectory=Server";
        public const string MenuRoot = "Window/Unity MCP Light";
    }
}
