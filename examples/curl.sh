#!/usr/bin/env bash
set -e

echo "health"
curl -s http://localhost:8081/health
echo

echo "habits"
curl -s http://localhost:8081/habits
echo

echo "create habit"
curl -s -X POST http://localhost:8081/habits \
  -H "Content-Type: application/json" \
  -d '{"name":"Медитация","period":"ежедневно"}'
echo

echo "check in habit 1"
curl -s -X POST http://localhost:8081/habits/1/checkins
echo

echo "stats"
curl -s http://localhost:8082/stats/summary
echo

echo "top habits"
curl -s "http://localhost:8082/stats/top?limit=3"
echo

echo "reminders"
curl -s http://localhost:8083/reminders/today
echo
