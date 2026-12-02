# Product Management

A full-stack product and inventory management application built with **.NET (ASP.NET Core, EF Core, SQL Server)** and **Angular**.

## Prerequisites

- [.NET 10+ SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (Windows/macOS) or Docker Engine + Compose plugin (Linux)
- [Node.js (LTS)](https://nodejs.org/) and Angular CLI (for the frontend)

## Quick Start — Local SQL Server (Docker)

The SQL Server 2022 container works identically on Windows (Docker Desktop / WSL2) and Linux.

> **Security Notes:**
> - No database credentials or default passwords are committed to version control.
> - `.env` is listed in `.gitignore`, and the container port is bound exclusively to `127.0.0.1` (localhost) so SQL Server is not exposed on external network interfaces.

1. Copy the environment template and set a strong `SA_PASSWORD` in `.env` (SQL Server requires at least 8 characters with 3 of: uppercase, lowercase, digits, symbols):

   - **Linux / macOS / Git Bash:**
     ```bash
     cp .env.example .env
     ```
   - **Windows (PowerShell):**
     ```powershell
     Copy-Item .env.example .env
     ```

   Then open `.env` and set `SA_PASSWORD` to a strong password of your choice.

   > **Note (Apple Silicon / ARM64 Linux):** If running on an ARM64 host, add `platform: linux/amd64` under the `sqlserver` service in `docker-compose.yml` or enable Rosetta/QEMU emulation in Docker Desktop.

2. Start SQL Server in the background:

   ```bash
   docker compose up -d
   ```

3. Verify the container is healthy:

   ```bash
   docker compose ps
   ```

## Backend Architecture

*(To be documented during backend implementation.)*

## API Endpoints

*(To be documented during backend implementation.)*

## Running Tests

*(To be documented during backend implementation.)*

## Frontend

*(To be documented during frontend implementation.)*
