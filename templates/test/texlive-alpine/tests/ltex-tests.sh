#!/bin/sh
# Runs ltex-ls-plus the way the LTeX+ extension does when it starts: from ltex.ltex-ls.path, with
# JAVA_HOME set to ltex.java.path. Fails if the server is missing or the Java version is too old.
JAVA_HOME=/usr/ /ltex-ls/bin/ltex-ls-plus --version | grep -q '"ltex-ls"'
