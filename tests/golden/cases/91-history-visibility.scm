# 91-history-visibility: Test that HISTORY.LOG appears in DIR
nologin
expect login:
sendlf root
prompt
send ECHO test1
prompt
send ECHO test2
prompt
send DIR
prompt
send LOGOUT
expectre login:
sendlf root
prompt
send DIR
prompt