# RuTeams

Full-stack team and assignment management repository with a `backend/` API and a `frontend/` web app.

## Repository Structure & Specs
- Backend API specification: `docs/backend-spec.md`
- Frontend specification: `docs/frontend-spec.md`
- Backend plan & rules: `backend/PLAN.md` and `backend/AGENTS.md`
- Frontend plan & rules: `frontend/PLAN.md` and `frontend/AGENTS.md`

## General Rules
- Check `docs/backend-spec.md` or `docs/frontend-spec.md`, and the relevant `PLAN.md` before writing code. When design decisions change during specification review (`grilling`), update the specification first, then update `PLAN.md`, and only then implement code.
- Never commit secrets, credentials, `.env` files, or build/dependency artifacts (`bin/`, `obj/`, `dist/`, `node_modules/`).
- Do not leave temporary debug artifacts or untracked scratch files behind when committing a step.