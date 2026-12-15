# MCP for Unity

Installed: CoplayDev MCP for Unity 10.3.0, commit `81542a7e86292b5c4c21b1782c5af23b567f45ce`.
Source: https://github.com/CoplayDev/unity-mcp
License: `unity-mcp/LICENSE`.

`Packages/manifest.json` references the bundled editor package. It was imported and compiled in Unity 6000.6.8f1; the package's test-runner hooks ran during the 27 passing EditMode tests. The game does not depend on a running MCP server.

To run the optional development bridge from this project directory:

```sh
python3 -m venv Tools/.unity-mcp-env
Tools/.unity-mcp-env/bin/pip install ./Tools/unity-mcp/Server
Tools/.unity-mcp-env/bin/mcp-for-unity --transport http --http-host 127.0.0.1 --http-port 8080
```

Open the MCP for Unity window in the editor, select local HTTP transport and connect to `http://127.0.0.1:8080`. Configure the preferred MCP client with `http://127.0.0.1:8080/mcp`. Connection is an optional development step; the release task verified package import and server installation, not a persistent Codex client connection. The server stays bound to loopback. This tool is not needed by players.
