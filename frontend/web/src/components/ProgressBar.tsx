interface ProgressBarProps {
  value: number
  className?: string
}

/** Barra de progresso 0–100 com animação suave. */
export function ProgressBar({ value, className = '' }: ProgressBarProps) {
  const clamped = Math.max(0, Math.min(100, Math.round(value)))
  return (
    <div className={`relative w-full overflow-hidden rounded bg-slate-700/50 ${className}`}>
      <div
        className="h-2 rounded bg-gradient-to-r from-sky-500 to-emerald-400 transition-[width] duration-300"
        style={{ width: `${clamped}%` }}
      />
    </div>
  )
}
