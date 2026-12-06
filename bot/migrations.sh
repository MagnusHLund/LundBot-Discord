#!/bin/bash

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

ENVIRONMENT=""
MIGRATION_NAME=""
UPDATE_DB=""
SETTINGS_FILE=""
DB_CONTAINER=""
PROFILE=""
CONNECTION_STRING=""
STARTED_BY_SCRIPT=false

# Project paths
INFRASTRUCTURE_PROJECT="$SCRIPT_DIR/src/LundBot.Infrastructure"
PRESENTATION_PROJECT="$SCRIPT_DIR/src/LundBot.Presentation"
MIGRATION_OUTPUT_DIRECTORY="Persistence/Migrations" # Inside of the Infrastructure project

check_dependencies() {
    if ! command -v jq >/dev/null 2>&1; then
        echo "ERROR: jq is not installed. Install jq to continue."
        exit 1
    fi

    if ! command -v dotnet >/dev/null 2>&1; then
        echo "ERROR: dotnet is not installed."
        exit 1
    fi

    if ! (cd "$SCRIPT_DIR" && dotnet tool restore); then
        echo "ERROR: Failed to restore the local .NET tools."
        exit 1
    fi

    if ! (cd "$SCRIPT_DIR" && dotnet ef --version >/dev/null 2>&1); then
        echo "ERROR: The pinned dotnet-ef tool is not available."
        exit 1
    fi

    if [ ! -d "$INFRASTRUCTURE_PROJECT" ]; then
        echo "ERROR: Infrastructure project not found:"
        echo "  $INFRASTRUCTURE_PROJECT"
        exit 1
    fi

    if [ ! -d "$PRESENTATION_PROJECT" ]; then
        echo "ERROR: Presentation project not found:"
        echo "  $PRESENTATION_PROJECT"
        exit 1
    fi
}


read_input() {
    echo "Choose environment (dev/prod): "
    read ENVIRONMENT

    if [ "$ENVIRONMENT" != "dev" ] && [ "$ENVIRONMENT" != "prod" ]; then
        echo "ERROR: Environment must be 'dev' or 'prod'."
        exit 1
    fi

    echo "Migration name: "
    read MIGRATION_NAME

    if [ -z "$MIGRATION_NAME" ]; then
        echo "ERROR: Migration name cannot be empty."
        exit 1
    fi

    echo "Should update database with migration? (y/n): "
    read UPDATE_DB

    if [ "$UPDATE_DB" != "y" ] && [ "$UPDATE_DB" != "n" ]; then
        echo "ERROR: Please answer 'y' or 'n'."
        exit 1
    fi
}


configure_environment() {
    if [ "$ENVIRONMENT" = "dev" ]; then
        SETTINGS_FILE="$PRESENTATION_PROJECT/appsettings.Development.json"
        DB_CONTAINER="lundbot-mariadb-dev"
        PROFILE="Development"
    else
        SETTINGS_FILE="$PRESENTATION_PROJECT/appsettings.Production.json"
        PROFILE="Production"
    fi

    if [ ! -f "$SETTINGS_FILE" ]; then
        echo "ERROR: Settings file not found:"
        echo "  $SETTINGS_FILE"
        exit 1
    fi
}


load_connection_string() {
    CONNECTION_STRING=$(jq -r '.Database.ConnectionString' "$SETTINGS_FILE")

    if [ -z "$CONNECTION_STRING" ] || [ "$CONNECTION_STRING" = "null" ]; then
        echo "ERROR: Connection string is missing or empty in:"
        echo "  $SETTINGS_FILE"
        exit 1
    fi

    if [ "$ENVIRONMENT" = "dev" ]; then
        CONNECTION_STRING=$(echo "$CONNECTION_STRING" |
            sed 's/Server=lundbot-mariadb-dev/Server=127.0.0.1/')
    fi
}


start_mariadb() {
    if [ "$ENVIRONMENT" != "dev" ]; then
        return
    fi

    local running
    running=$(docker ps --filter "name=$DB_CONTAINER" --format "{{.Names}}")

    if [ "$running" = "$DB_CONTAINER" ]; then
        echo "MariaDB dev container already running."
        return
    fi

    if ! docker info >/dev/null 2>&1; then
        echo "ERROR: Cannot start MariaDB dev container because Docker is not running."
        exit 1
    fi

    echo "Starting MariaDB dev container..."
    docker compose --profile "$PROFILE" up -d mariadb-dev

    if [ $? -ne 0 ]; then
        echo "ERROR: Failed to start MariaDB dev container."
        exit 1
    fi

    STARTED_BY_SCRIPT=true
}


wait_for_mariadb() {
    if [ "$ENVIRONMENT" != "dev" ]; then
        return
    fi

    echo "Waiting for MariaDB to become ready..."

    local status=""

    for i in {1..30}; do
        status=$(docker inspect \
            --format='{{.State.Health.Status}}' \
            "$DB_CONTAINER" 2>/dev/null)

        if [ "$status" = "healthy" ]; then
            echo "MariaDB is ready."
            return
        fi

        if [ "$status" = "unhealthy" ]; then
            echo "ERROR: MariaDB container became unhealthy."

            docker inspect \
                --format='{{range .State.Health.Log}}{{println .Output}}{{end}}' \
                "$DB_CONTAINER"

            exit 1
        fi

        echo "MariaDB not ready yet... ($i)"
        sleep 1
    done

    echo "ERROR: MariaDB did not become ready in time."
    exit 1
}


run_migrations() {
    export EF_CONNECTION_STRING="$CONNECTION_STRING"

    echo "Adding migration..."
    (
        cd "$SCRIPT_DIR"
        dotnet ef migrations add "$MIGRATION_NAME" \
            --project "$INFRASTRUCTURE_PROJECT" \
            --startup-project "$PRESENTATION_PROJECT" \
            --output-dir "$MIGRATION_OUTPUT_DIRECTORY"
    )

    if [ $? -ne 0 ]; then
        echo "ERROR: Failed to add migration."
        exit 1
    fi

    if [ "$UPDATE_DB" != "y" ]; then
        echo "Skipping database update."
        return
    fi

    echo "Updating database..."
    (
        cd "$SCRIPT_DIR"
        dotnet ef database update \
            --project "$INFRASTRUCTURE_PROJECT" \
            --startup-project "$PRESENTATION_PROJECT" \
            --connection "$CONNECTION_STRING"
    )

    if [ $? -ne 0 ]; then
        echo "ERROR: Failed to update database."
        exit 1
    fi
}


cleanup() {
    if [ "$ENVIRONMENT" = "dev" ] && [ "$STARTED_BY_SCRIPT" = true ]; then
        echo "Stopping MariaDB dev container..."
        docker compose --profile "$PROFILE" down
    fi
}


main() {
    trap cleanup EXIT

    check_dependencies
    read_input
    configure_environment
    load_connection_string
    start_mariadb
    wait_for_mariadb
    run_migrations
    cleanup

    echo "Done."
}

main
