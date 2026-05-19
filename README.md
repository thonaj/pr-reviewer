# 🤖 PR Reviewer - AI-Powered Code Review for Clean Architecture & Security

A **GitHub Action** that uses **Semantic Kernel** and AI to automatically review C# pull requests for **Clean Architecture** violations and **security vulnerabilities**.

## Features

- 🏗️ **Clean Architecture Analysis** - 12 rules covering layer violations, encapsulation, DI, naming, async patterns, and more
- 🔒 **Security Vulnerability Detection** - 12 rules covering SQL injection, XSS, hardcoded secrets, and more
- 🤖 **Multi-LLM Support** - Works with OpenAI, Anthropic, Google Gemini, Grok (xAI), and DeepSeek
- 💬 **Inline PR Comments** - Issues are posted directly on the relevant lines of code
- 📝 **Summary Comment** - A comprehensive overview with scores and categorized findings
- ⚡ **GitHub Actions Native** - Simple YAML configuration, no hosting required

## Quick Start

### 1. Add the workflow to your repository

Create `.github/workflows/pr-review.yml` in any C# repository:

```yaml
name: PR Review

on:
  pull_request:
    types: [opened, synchronize, reopened]
    paths:
      - '**/*.cs'

jobs:
  review:
    runs-on: ubuntu-latest
    steps:
      - uses: thonaj/pr-reviewer@v1
        with:
          api_key: ${{ secrets.LLM_API_KEY }}
```

### 2. Add your API key as a GitHub secret

Go to your repo → **Settings** → **Secrets and variables** → **Actions** → Add `LLM_API_KEY`

### 3. Open a PR

That's it! The reviewer will automatically analyze all changed C# files.

## Configuration

### Inputs

| Input | Required | Default | Description |
|-------|----------|---------|-------------|
| `api_key` | ✅ | - | LLM provider API key |
| `llm_provider` | ❌ | `openai` | Provider: `openai`, `anthropic`, `google`, `grok`, `deepseek` |
| `model` | ❌ | *provider default* | Model name override |
| `severity_threshold` | ❌ | `warning` | Min severity: `info`, `warning`, `error` |
| `max_files` | ❌ | `20` | Max files to analyze per run |
| `check_architecture` | ❌ | `true` | Enable/disable architecture checks |
| `check_security` | ❌ | `true` | Enable/disable security checks |
| `post_inline_comments` | ❌ | `true` | Post inline PR comments |
| `post_summary_comment` | ❌ | `true` | Post summary PR comment |

### Examples

**Using Anthropic Claude:**
```yaml
- uses: thonaj/pr-reviewer@v1
  with:
    api_key: ${{ secrets.ANTHROPIC_API_KEY }}
    llm_provider: anthropic
```

**Security-only review with Grok:**
```yaml
- uses: thonaj/pr-reviewer@v1
  with:
    api_key: ${{ secrets.GROK_API_KEY }}
    llm_provider: grok
    check_architecture: false
```

**Strict mode (only report errors):**
```yaml
- uses: thonaj/pr-reviewer@v1
  with:
    api_key: ${{ secrets.OPENAI_API_KEY }}
    severity_threshold: error
```

## What It Checks

### 🏗️ Clean Architecture (12 Rules)

| # | Rule | Description |
|---|------|-------------|
| 1 | **Layer Dependency** | Core must not reference Infrastructure/Api |
| 2 | **Entity Encapsulation** | Entities should use private/init setters |
| 3 | **Interface Segregation** | Keep interfaces focused and lean |
| 4 | **DI Compliance** | Use constructor injection, avoid `new()` |
| 5 | **No Infrastructure Leakage** | No EF Core/HTTP types in Core |
| 6 | **Naming Conventions** | I-prefix interfaces, PascalCase |
| 7 | **Method Complexity** | Keep methods under 30 lines |
| 8 | **Async Patterns** | Proper async/await usage |
| 9 | **Namespace Alignment** | Match folder structure |
| 10 | **Record Usage** | Use records for DTOs |
| 11 | **Separation of Concerns** | Business logic in services, not controllers |
| 12 | **Immutability** | Value objects should be immutable |

### 🔒 Security (12 Rules)

| # | Rule | Description |
|---|------|-------------|
| 1 | **SQL Injection** | Parameterized queries required |
| 2 | **Hardcoded Secrets** | No API keys/passwords in code |
| 3 | **XSS** | Sanitize user input |
| 4 | **Insecure Deserialization** | Safe deserialization settings |
| 5 | **Command Injection** | Validate process arguments |
| 6 | **Path Traversal** | Sanitize file paths |
| 7 | **Weak Cryptography** | No MD5/SHA1/ECB |
| 8 | **Missing Authorization** | Protect endpoints |
| 9 | **Open Redirect** | Validate redirect URLs |
| 10 | **Information Disclosure** | No stack traces to clients |
| 11 | **IDOR** | Verify resource ownership |
| 12 | **Input Validation** | Validate all inputs |

## Architecture

```
┌─────────────────────────────────────────────┐
│  GitHub PR (opened/synchronized)             │
└───────────────────┬─────────────────────────┘
                    ▼
┌─────────────────────────────────────────────┐
│  GitHub Actions Workflow                     │
│  Uses: thonaj/pr-reviewer@v1                │
└───────────────────┬─────────────────────────┘
                    ▼
┌─────────────────────────────────────────────┐
│  .NET Console App (Semantic Kernel)          │
│  ├── CleanArchitecturePlugin                 │
│  ├── SecurityPlugin                          │
│  └── GitHubCommentService (Octokit)          │
└───────────────────┬─────────────────────────┘
                    ▼
┌─────────────────────────────────────────────┐
│  LLM (OpenAI / Anthropic / Google / etc.)    │
│  Returns structured JSON findings            │
└───────────────────┬─────────────────────────┘
                    ▼
┌─────────────────────────────────────────────┐
│  PR Comments (inline + summary)              │
└─────────────────────────────────────────────┘
```

## Development

### Prerequisites

- .NET 9 SDK
- An API key for your chosen LLM provider

### Build & Test Locally

```bash
# Clone the repo
git clone https://github.com/thonaj/pr-reviewer.git
cd pr-reviewer

# Build
dotnet build src/PrReviewer/PrReviewer.csproj

# Run locally (requires a PR to test against)
dotnet run --project src/PrReviewer/PrReviewer.csproj -- \
  --provider openai \
  --api-key $OPENAI_API_KEY \
  --github-token $GITHUB_TOKEN \
  --owner thonaj \
  --repo repo-parser \
  --pr 1
```

## License

MIT
