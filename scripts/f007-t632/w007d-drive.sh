#!/system/bin/sh
# T632 camera path (adb input only). Usage: sh w007d-drive.sh <seconds>
# The fixed path is four one-finger pans of 600 ms, 4 s apart, repeated: down, up, left, right. It never starts on the dev overlay (top 640 px) or the bottom HUD.
# In looks whose world fits the screen the pans do nothing visible; the input load is identical for every look.
end=$(( $(date +%s) + $1 ))
while [ "$(date +%s)" -lt "$end" ]; do
  input swipe 540 1500 540 1000 600; sleep 4
  input swipe 540 1000 540 1500 600; sleep 4
  input swipe 900 1250 200 1250 600; sleep 4
  input swipe 200 1250 900 1250 600; sleep 4
done
