# 93-history-after-logout: Test that HISTORY.LOG appears after logout
nologin
expect login:
sendlf root
prompt
send ECHO test1
prompt
send LOGOUT
expect login:
sendlf root
prompt
send DIR
prompt