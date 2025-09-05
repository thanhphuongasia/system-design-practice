#!/bin/bash

# Run Telemetry Gateway with IMPROVED implementation
echo "🚀 Starting Telemetry Gateway with IMPROVED implementation..."
echo "   - ArrayPool buffer management"
echo "   - Message boundary handling"
echo "   - Asynchronous processing"
echo "   - Backpressure control"
echo "   - Connection timeouts"
echo "   - Performance metrics"
echo ""

cd muscar.auto.telemetry-gateway
dotnet run -- --improved
