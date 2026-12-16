cmake_minimum_required(VERSION 3.20)
project(ets2-telemetry-server LANGUAGES CXX)

if(NOT WIN32 OR NOT CMAKE_SIZEOF_VOID_P EQUAL 8)
	message(FATAL_ERROR "The plugin must be built for 64-bit Windows, like the game")
endif()

if(NOT CMAKE_BUILD_TYPE AND NOT CMAKE_CONFIGURATION_TYPES)
	set(CMAKE_BUILD_TYPE Release)
endif()

add_library(ets2-telemetry-server MODULE src/telemetry.cpp src/input.cpp src/plugin.def)
set_target_properties(ets2-telemetry-server PROPERTIES PREFIX "")
target_compile_features(ets2-telemetry-server PRIVATE cxx_std_17)
target_include_directories(ets2-telemetry-server SYSTEM PRIVATE scs_sdk/include)

# The game folder must not need any extra runtime DLLs
if(MSVC)
	set_property(TARGET ets2-telemetry-server PROPERTY MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>")
	target_compile_options(ets2-telemetry-server PRIVATE /W4 /guard:cf)
	target_link_options(ets2-telemetry-server PRIVATE /guard:cf)
else()
	target_compile_options(ets2-telemetry-server PRIVATE -Wall -Wextra -fno-exceptions -fno-rtti)
	target_link_options(ets2-telemetry-server PRIVATE -static -s -Wl,--no-insert-timestamp,--dynamicbase,--nxcompat,--high-entropy-va)
endif()
