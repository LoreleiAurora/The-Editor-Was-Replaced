# -- Config ------------------------------------------------
GAME_DIR  := $(HOME)/Library/Application Support/Steam/steamapps/common/The Farmer Was Replaced
APP_BUNDLE := $(GAME_DIR)/TheFarmerWasReplaced.app
MANAGED   := $(APP_BUNDLE)/Contents/Resources/Data/Managed
PLUGINS   := $(GAME_DIR)/BepInEx/plugins
LOG       := $(GAME_DIR)/BepInEx/LogOutput.log
SAVES     := $(HOME)/Library/Application Support/unity.Wentos
CONFIG    := Release

# -- Targets ------------------------------------------------

.PHONY: all build restore clean format watch run build-run \
        tail-log decompile open-saves open-plugins hooks \
        package prepare help

all: build

# Build the mod (auto-copies DLL to BepInEx/plugins/)
build:
	@echo "Building TheEditorWasReplaced..."
	dotnet build -c $(CONFIG)

# Restore NuGet packages and dotnet tools
restore:
	@echo "Restoring dotnet tools..."
	@export DOTNET_ROLL_FORWARD=Major; \
	dotnet tool restore
	@echo "[OK]   Tools restored (dotnet-format, ilspycmd, husky)"
	@echo "Restoring NuGet packages..."
	dotnet restore

# Clean build artifacts
clean:
	@echo "Cleaning..."
	dotnet clean -c $(CONFIG)
	rm -rf bin decompiled obj

# Format code with dotnet format
format:
	@echo "Formatting..."
	dotnet format TheEditorWasReplaced.slnx

# Watch for changes and auto-rebuild
watch:
	@echo "Watching for changes (Ctrl+C to stop)..."
	dotnet watch --project TheEditorWasReplaced.csproj -c $(CONFIG)

# Launch the game with BepInEx
run:
	@echo "Launching game..."
	cd "$(GAME_DIR)" && ./run_bepinex.sh "./TheFarmerWasReplaced.app"

# Build, then launch
build-run: build
	@echo "Build complete -- launching game..."
	cd "$(GAME_DIR)" && ./run_bepinex.sh "./TheFarmerWasReplaced.app"

# Tail the BepInEx log
tail-log:
	@echo "Tailing BepInEx log (Ctrl+C to stop)..."
	tail -f "$(LOG)"

# Decompile the game's Core.dll for reference
decompile:
	@echo "Decompiling Core.dll..."
	@mkdir -p decompiled/Core
	DOTNET_ROLL_FORWARD=Major ilspycmd -p "$(MANAGED)/Core.dll" -o ./decompiled/Core
	@echo "Done -- see ./decompiled/Core/"

# Open the save folder in Finder
open-saves:
	@open "$(SAVES)"

# Open the plugins folder in Finder
open-plugins:
	@open "$(PLUGINS)"

# Assemble the Thunderstore package zip (dist/The_Editor_Was_Replaced.zip)
package:
	@bash tools/make-package.sh

# Install Husky.Net git hooks
hooks:
	@echo "Setting up Husky.Net git hooks..."
	@export DOTNET_ROLL_FORWARD=Major; \
	dotnet tool restore; \
	dotnet husky install
	@echo "[OK] Git hooks installed"

# -- Prepare ------------------------------------------------

# Set up the full development environment from scratch
prepare:
	@echo "TheEditorWasReplaced - Environment Setup"
	@echo ""
	@# 1. Verify the game is installed
	@if [ ! -d "$(GAME_DIR)" ]; then \
		echo "[FAIL] Game not found at: $(GAME_DIR)"; \
		echo "   Install the game via Steam first."; \
		exit 1; \
	else \
		echo "[OK]   Game found: $(GAME_DIR)"; \
	fi
	@# 2. Verify game assemblies exist
	@if [ ! -f "$(MANAGED)/Core.dll" ]; then \
		echo "[FAIL] Core.dll not found at: $(MANAGED)/Core.dll"; \
		echo "   Verify the game installation."; \
		exit 1; \
	else \
		echo "[OK]   Game assemblies found"; \
	fi
	@# 3. Verify BepInEx is installed
	@if [ ! -d "$(GAME_DIR)/BepInEx" ]; then \
		echo "[FAIL] BepInEx not found at: $(GAME_DIR)/BepInEx"; \
		echo "   Install BepInEx Unix x64 from:"; \
		echo "   https://github.com/BepInEx/BepInEx/releases"; \
		echo "   Extract into $(GAME_DIR)/ and run the game once."; \
		echo "   Then re-run: make prepare"; \
		exit 1; \
	else \
		echo "[OK]   BepInEx found"; \
	fi
	@# 4. Verify BepInEx plugins folder exists
	@if [ ! -d "$(PLUGINS)" ]; then \
		echo "   Creating BepInEx/plugins/ folder..."; \
		mkdir -p "$(PLUGINS)"; \
		echo "[OK]   BepInEx/plugins/ ready"; \
	else \
		echo "[OK]   BepInEx/plugins/ exists"; \
	fi
	@# 5. Verify .NET SDK
	@echo "   Checking .NET SDK..."
	@if ! command -v dotnet >/dev/null 2>&1; then \
		echo "[FAIL] dotnet not found. Install .NET SDK:"; \
		echo "   brew install --cask dotnet-sdk"; \
		exit 1; \
	else \
		echo "[OK]   .NET SDK: $$(dotnet --version)"; \
	fi
	@# 6. Restore NuGet packages and dotnet tools
	@$(MAKE) restore
	@# 7. Install Husky.Net git hooks
	@$(MAKE) hooks
	@# 8. Decompile Core.dll for reference
	@$(MAKE) decompile
	@# 9. Build the mod
	@$(MAKE) build
	@# 10. Done
	@echo ""
	@echo "Setup complete!"
	@echo ""
	@echo "Next steps:"
	@echo "  make build-run    -- Build + launch the game"
	@echo "  make tail-log     -- Watch BepInEx logs"
	@echo "  make watch        -- Auto-rebuild on file save"
	@echo "  make help         -- See all available commands"
	@echo ""

# -- Help ----------------------------------------------------

help:
	@echo "TheEditorWasReplaced - Makefile targets"
	@echo ""
	@echo "  make prepare      Set up the full dev environment (first run)"
	@echo "  make hooks        Install Husky.Net git hooks"
	@echo "  make build        Build the mod (auto-copies to BepInEx/plugins/)"
	@echo "  make build-run    Build and launch the game"
	@echo "  make run          Launch the game (without building)"
	@echo "  make watch        Auto-rebuild on file changes"
	@echo "  make restore      Restore NuGet packages and dotnet tools"
	@echo "  make clean        Clean build artifacts (bin/, obj/)"
	@echo "  make format       Run dotnet format"
	@echo "  make tail-log     Tail the BepInEx log"
	@echo "  make decompile    Decompile Core.dll to ./decompiled/Core/"
	@echo "  make open-saves   Open the save folder in Finder"
	@echo "  make open-plugins Open the BepInEx plugins folder in Finder"
	@echo "  make package      Assemble the Thunderstore package zip"
	@echo "  make help         Show this help"
	@echo ""
	@echo "Override CONFIG:"
	@echo "  make build CONFIG=Debug"
