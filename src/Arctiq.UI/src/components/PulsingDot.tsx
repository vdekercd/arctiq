export function PulsingDot() {
  return (
    <span
      style={{
        display: 'inline-block',
        width: 6,
        height: 6,
        borderRadius: '50%',
        background: 'var(--warning)',
        animation: 'pulse 1.4s ease-in-out infinite',
      }}
    />
  )
}
