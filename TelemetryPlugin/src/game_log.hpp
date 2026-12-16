// Writes to the log of the game (game.log.txt).
#pragma once

#include <cstdio>

#include "scssdk.h"

class GameLog {
public:
	void attach(scs_log_t log) { log_ = log; }

	void message(const char *text, const char *detail = "") const { write(SCS_LOG_TYPE_message, text, detail); }
	void warning(const char *text, const char *detail = "") const { write(SCS_LOG_TYPE_warning, text, detail); }
	void error(const char *text, const char *detail = "") const { write(SCS_LOG_TYPE_error, text, detail); }

private:
	void write(scs_log_type_t type, const char *text, const char *detail) const {
		if (log_ == nullptr)
			return;

		char line[256];
		std::snprintf(line, sizeof(line), "[ets2-telemetry-server] %s%s", text, detail);
		log_(type, line);
	}

	scs_log_t log_ = nullptr;
};
