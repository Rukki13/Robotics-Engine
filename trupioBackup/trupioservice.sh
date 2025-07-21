#!/bin/bash

/home/truuser/startup.sh

sleep 1

while pgrep -x "TruIoPi" > /dev/null
do
   echo "Running"
   sleep 1
done
echo "done"
