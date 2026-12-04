# 90-history-persist: Test history persistence across logout/login
# Login, run commands, logout, login again, verify history persists
nologin
expect login:
sendlf root
prompt
send ECHO persist1
prompt
send ECHO persist2
prompt
sendnowait LOGOUT
expect login:
sendlf root
prompt
send HISTORY
prompt