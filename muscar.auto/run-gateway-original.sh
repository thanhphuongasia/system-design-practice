#!/bin/bash

# Run Telemetry Gateway with ORIGINAL implementation
echo "📝 Starting Telemetry Gateway with ORIGINAL implementation..."
echo "   - Basic TCP handling"
echo "   - Memory leak risk"
echo "   - Blocking processing"
echo "   - No backpressure control"
echo ""

cd muscar.auto.telemetry-gateway
dotnet run -- --original
