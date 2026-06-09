# MCP-Prompts Integration

Reusable prompt templates for the VR MIDI Piano workstream. Import into
the [sparesparrow/mcp-prompts](https://github.com/sparesparrow/mcp-prompts)
server with:

```bash
mcp-prompts import mcp-integration/prompts/*.json
```

Each file is a versioned `Prompt` object — bump the `version` field on
breaking changes and add the new file alongside the old one.
