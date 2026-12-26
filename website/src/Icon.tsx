const paths = {
  play: 'M4 2.5l9 5.5-9 5.5z',
  pause: 'M4 3h3v10H4zM9 3h3v10H9z',
  download: 'M8 2v8M4.5 6.8L8 10.3l3.5-3.5M2.5 14h11',
  check: 'M3 8.5l3.3 3.3L13 4.6',
  cross: 'M4 4l8 8M12 4l-8 8',
}

/** 播放與暫停是實心圖形，其餘是線條 */
export function Icon({ name }: { name: keyof typeof paths }) {
  const solid = name === 'play' || name === 'pause'
  return (
    <svg
      className="icon"
      viewBox="0 0 16 16"
      width="16"
      height="16"
      aria-hidden="true"
      fill={solid ? 'currentColor' : 'none'}
      stroke={solid ? 'none' : 'currentColor'}
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      <path d={paths[name]} />
    </svg>
  )
}
