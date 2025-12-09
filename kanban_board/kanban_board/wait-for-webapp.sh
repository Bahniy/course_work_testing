#!/bin/bash
set -e

echo "Waiting for webapp to be ready..."

# Wait for the webapp to be accessible
max_attempts=30
attempt=0

while [ $attempt -lt $max_attempts ]; do
    if curl -f http://webapp:8080 > /dev/null 2>&1; then
        echo "Webapp is ready!"
        break
    fi
    
    attempt=$((attempt + 1))
    echo "Attempt $attempt/$max_attempts: Webapp not ready yet, waiting..."
    sleep 2
done

if [ $attempt -eq $max_attempts ]; then
    echo "ERROR: Webapp failed to become ready after $max_attempts attempts"
    exit 1
fi

echo "Starting tests..."
exec "$@"

