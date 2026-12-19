import AppKit
import Combine
import SwiftUI

@main
struct PomodoroMacApp: App {
    var body: some Scene {
        WindowGroup {
            TimerView()
                .frame(minWidth: 440, minHeight: 520)
        }
        .windowResizability(.contentSize)
    }
}

enum TimerMode: String, CaseIterable, Identifiable {
    case focus = "집중"
    case rest = "휴식"
    var id: String { rawValue }
}

@MainActor
final class PomodoroModel: ObservableObject {
    @Published var mode: TimerMode = .focus
    @Published var focusMinutes = 25
    @Published var restMinutes = 5
    @Published var remaining = 25 * 60
    @Published var isRunning = false
    @Published var message = "집중할 준비가 되면 시작을 누르세요."

    var clock: String {
        String(format: "%02d:%02d", remaining / 60, remaining % 60)
    }

    func select(_ next: TimerMode) {
        mode = next
        reset()
        message = next == .focus ? "집중할 준비가 되면 시작을 누르세요." : "잠깐 쉬어 가세요."
    }

    func toggle() {
        isRunning.toggle()
        message = isRunning ? (mode == .focus ? "집중 중…" : "휴식 중…") : "일시 정지했어요."
    }

    func reset() {
        isRunning = false
        remaining = (mode == .focus ? focusMinutes : restMinutes) * 60
    }

    func refreshIfPaused() {
        if !isRunning { remaining = (mode == .focus ? focusMinutes : restMinutes) * 60 }
    }

    func tick() {
        guard isRunning else { return }
        if remaining > 0 {
            remaining -= 1
        } else {
            isRunning = false
            message = mode == .focus ? "집중 시간이 끝났어요. 휴식해 보세요!" : "휴식이 끝났어요. 다시 집중해 볼까요?"
            NSSound(named: NSSound.Name("Glass"))?.play()
        }
    }
}

struct TimerView: View {
    @StateObject private var model = PomodoroModel()
    private let accent = Color(red: 0.91, green: 0.40, blue: 0.33)
    private let restColor = Color(red: 0.30, green: 0.61, blue: 0.51)

    var body: some View {
        VStack(spacing: 20) {
            Text("뽀모도로 타이머")
                .font(.system(size: 28, weight: .bold))
            Text("집중하고, 잠깐 쉬어 가세요.")
                .foregroundStyle(.secondary)

            Picker("모드", selection: Binding(
                get: { model.mode },
                set: { model.select($0) }
            )) {
                ForEach(TimerMode.allCases) { mode in
                    Text(mode.rawValue).tag(mode)
                }
            }
            .pickerStyle(.segmented)
            .frame(maxWidth: 260)

            Text(model.clock)
                .font(.system(size: 94, weight: .bold, design: .rounded))
                .monospacedDigit()
                .foregroundStyle(model.mode == .focus ? accent : restColor)
                .padding(.vertical, 4)

            HStack(spacing: 12) {
                Button(model.isRunning ? "일시 정지" : "시작") { model.toggle() }
                    .keyboardShortcut(.defaultAction)
                Button("초기화") { model.reset() }
            }
            .controlSize(.large)

            Text(model.message)
                .foregroundStyle(.secondary)
                .frame(minHeight: 22)

            Divider().padding(.top, 4)
            Text("시간 설정 (분)")
                .font(.headline)
                .frame(maxWidth: .infinity, alignment: .leading)

            HStack {
                Stepper("집중 \(model.focusMinutes)분", value: $model.focusMinutes, in: 1...180)
                    .onChange(of: model.focusMinutes) { _ in
                        if model.mode == .focus { model.refreshIfPaused() }
                    }
                Spacer(minLength: 16)
                Stepper("휴식 \(model.restMinutes)분", value: $model.restMinutes, in: 1...60)
                    .onChange(of: model.restMinutes) { _ in
                        if model.mode == .rest { model.refreshIfPaused() }
                    }
            }
        }
        .padding(30)
        .background(Color(red: 1.0, green: 0.97, blue: 0.95))
        .onReceive(Timer.publish(every: 1, on: .main, in: .common).autoconnect()) { _ in
            model.tick()
        }
    }
}
