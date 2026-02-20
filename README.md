# Securing Applications with OAuth2 and OpenID Connect

**A Practical Guide to Modern Authentication for Developers**

I've spent 13+ years building and maintaining identity systems — SSO, OAuth2, OpenID Connect — at a healthcare organization where getting auth wrong isn't just a bug, it's a compliance violation.

This repo is the companion to my book: **[Securing Applications with OAuth2 and OpenID Connect](https://leanpub.com/oidc-auth)**

## What's in the book

The book walks you through building a complete authentication and authorization stack in ASP.NET Core, from scratch. No magic. No "just install this NuGet package and trust that it works." You'll understand _why_ the code works, because you'll watch it break first and then fix it.

Here's what we cover across 10 chapters:

- **Chapters 1–4**: Cookie auth, external providers (GitHub), claim transformation, and the temporary cookie pattern for federated identity
- **Chapter 5**: OpenID Connect with Duende IdentityServer — centralizing authentication so your apps don't each reinvent the wheel
- **Chapter 6**: Securing API access with bearer tokens
- **Chapter 7**: Refresh tokens, automatic token renewal, and the gotchas that silently break your auth at 2 AM
- **Chapter 8**: Scope-based authorization — same user, different clients, different capabilities
- **Chapter 9**: Claims-based authorization — same client, different users, different outcomes
- **Chapter 10**: Resource-based authorization (BOLA/IDOR prevention) — because a valid token with the right scope and the right role still shouldn't let you read someone else's data

By the end, you'll have a four-layer authorization model: Authentication → Scopes → Claims → Resource ownership. All four must pass. That's how production systems work.

## Why this book in 2026

LLMs write auth code that compiles, passes tests, and ships to production with subtle misconfigurations that won't surface until they surface as a security breach. This book teaches you enough to ask the right questions — to catch what the AI gets wrong.

A second edition covering MCP server authorization and agentic security is in the works.

## Companion code

All chapter projects are in this repo. Each chapter is a standalone runnable project.

## Get the book

📖 **[Securing Applications with OAuth2 and OpenID Connect on Leanpub](https://leanpub.com/oidc-auth)**

## About the author

Sangeet Agarwal — Principal Software Developer, 13+ years building identity infrastructure in healthcare technology. I believe the best way to learn auth is to break it first.
