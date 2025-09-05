#!/bin/bash

# Kill all Muscar Auto processes
echo "🔍 Checking for Muscar Auto processes..."

# Kill processes by name
pkill -f "muscar.auto" 2>/dev/null

# Kill processes using port 12345
PORT_PIDS=$(lsof -ti:12345 2>/dev/null)
if [ ! -z "$PORT_PIDS" ]; then
    echo "🔫 Killing processes using port 12345: $PORT_PIDS"
    echo $PORT_PIDS | xargs kill -9 2>/dev/null
fi

# Wait a moment for processes to terminate
sleep 1

# Check if any processes are still running
REMAINING=$(ps aux | grep -E "(muscar|dotnet.*muscar)" | grep -v grep)
if [ ! -z "$REMAINING" ]; then
    echo "⚠️  Some processes may still be running:"
    echo "$REMAINING"
    echo "You may need to kill them manually with: kill -9 <PID>"
else
    echo "✅ All Muscar Auto processes have been terminated"
fi

echo "🔍 Port 12345 status:"
lsof -i :12345 || echo "Port 12345 is free"
