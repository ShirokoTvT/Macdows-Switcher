import SwiftUI
import AppKit
import Foundation
import Dispatch

@main
struct MacdowsSwitcherApp: App {
    var body: some Scene {
        WindowGroup("Macdows Switcher") {
            ContentView()
                .frame(width: 440, height: 300)
        }
        .windowResizability(.contentSize)

        MenuBarExtra("Macdows Switcher", systemImage: "arrow.triangle.2.circlepath") {
            Button("打开 Macdows Switcher") {
                NSApp.activate(ignoringOtherApps: true)
                for window in NSApp.windows {
                    window.makeKeyAndOrderFront(nil)
                }
                if NSApp.windows.isEmpty {
                    NSApp.sendAction(Selector(("showWindow:")), to: nil, from: nil)
                }
            }
            Divider()
            Button("退出 Macdows Switcher") {
                NSApp.terminate(nil)
            }
        }
    }
}

struct ContentView: View {
    @State private var selectedSystem = "Windows"
    @State private var showConfirmation = false
    @State private var showError = false
    @State private var errorMessage = ""
    @State private var isApplying = false

    var body: some View {
        VStack(spacing: 18) {
            Image(nsImage: NSImage(contentsOfFile:
                Bundle.main.path(forResource: "OS-Switcher-Icon", ofType: "icns") ?? ""
            ) ?? NSImage())
                .resizable()
                .scaledToFit()
                .frame(width: 76, height: 76)

            Text("选择重启后的系统")
                .font(.title2.weight(.semibold))

            Picker("启动系统", selection: $selectedSystem) {
                Text("Windows").tag("Windows")
                Text("macOS").tag("macOS")
            }
            .pickerStyle(.segmented)
            .frame(width: 260)

            Text("选择会写入一次性启动目标，重启后由 OpenCore 读取并清除；取消不会修改启动项。")
                .font(.footnote)
                .foregroundStyle(.secondary)
                .multilineTextAlignment(.center)
                .frame(maxWidth: 360)

            Button("应用选择并重启") {
                showConfirmation = true
            }
            .buttonStyle(.borderedProminent)
            .disabled(isApplying)

            if isApplying {
                ProgressView()
                    .controlSize(.small)
            }
        }
        .padding(24)
        .confirmationDialog(
            "确认下一次启动",
            isPresented: $showConfirmation,
            titleVisibility: .visible
        ) {
            Button("设置并重启", role: .destructive) {
                applySelection()
            }
            Button("取消", role: .cancel) { }
        } message: {
            Text("将下一次启动设置为 \(selectedSystem)，并立即重启。\n只会写入一次性启动目标；取消不会修改启动项。")
        }
        .alert("操作失败", isPresented: $showError) {
            Button("好", role: .cancel) { }
        } message: {
            Text(errorMessage)
        }
    }

    private func applySelection() {
        if isApplying {
            return
        }

        isApplying = true
        BootSwitcher.apply(selectedSystem: selectedSystem) { result in
            DispatchQueue.main.async {
                isApplying = false
                if case .failure(let error) = result {
                    errorMessage = error.localizedDescription
                    showError = true
                }
            }
        }
    }
}

private enum BootSwitcherError: LocalizedError {
    case unsupportedTarget
    case osascriptFailed(String)

    var errorDescription: String? {
        switch self {
        case .unsupportedTarget:
            return "不支持的目标系统。"
        case .osascriptFailed(let message):
            return message
        }
    }
}

private struct BootSwitcher {
    // macOS 26 can refuse Global BootNext writes; OpenCore's actual one-shot
    // variable is OCBtNext under its own vendor GUID.
    private static let openCoreVendorGUID = "4D1FDA02-38C7-4A6A-9CC6-4BCCA8B30102"

    static func apply(
        selectedSystem: String,
        completion: @escaping (Result<Void, Error>) -> Void
    ) {
        let bootNextValue: String
        switch selectedSystem {
        case "Windows":
            // Boot0000: Windows Boot Manager.
            bootNextValue = "%00%00"
        case "macOS":
            // Boot0080: macOS Preboot boot.efi.
            bootNextValue = "%80%00"
        default:
            completion(.failure(BootSwitcherError.unsupportedTarget))
            return
        }

        let command =
            "/usr/sbin/nvram '\(openCoreVendorGUID):OCBtNext=\(bootNextValue)' && " +
            "/usr/sbin/nvram '\(openCoreVendorGUID):OCBtNext' | " +
            "/usr/bin/awk '{print $NF}' | /usr/bin/grep -i -x -q '\(bootNextValue)' && " +
            "/sbin/shutdown -r now"

        let script = "do shell script \"\(command)\" with administrator privileges"

        DispatchQueue.global(qos: .userInitiated).async {
            let process = Process()
            process.executableURL = URL(fileURLWithPath: "/usr/bin/osascript")
            process.arguments = ["-e", script]

            let errorPipe = Pipe()
            process.standardError = errorPipe
            process.standardOutput = FileHandle.nullDevice

            do {
                try process.run()
                process.waitUntilExit()

                let errorData = errorPipe.fileHandleForReading.readDataToEndOfFile()
                let message = String(data: errorData, encoding: .utf8)?
                    .trimmingCharacters(in: .whitespacesAndNewlines) ?? ""

                if process.terminationStatus == 0 {
                    completion(.success(()))
                } else {
                    let detail = message.isEmpty
                        ? "osascript 退出码 \(process.terminationStatus)"
                        : message
                    completion(.failure(BootSwitcherError.osascriptFailed(detail)))
                }
            } catch {
                completion(.failure(error))
            }
        }
    }
}
