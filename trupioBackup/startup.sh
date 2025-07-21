/home/truuser/killProcesses.sh

/home/truuser/startCan.sh
echo "starting TruPiO..."
#[ -f /home/truuser/testLog.txt ] && mv /home/truuser/testLog.txt /home/truuser/testLogOld.txt
chmod +x /home/truuser/TruIoPi/TruIoPi
/home/truuser/TruIoPi/TruIoPi > /home/truuser/logs/trupio.$(date +%Y_%m_%d__%H_%M).txt &
echo "done"

