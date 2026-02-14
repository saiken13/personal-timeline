// src/hooks/useTimeline.ts
import { useTimelineContext } from '../context/TimelineContext';

export const useTimeline = () => {
  return useTimelineContext();
};

export default useTimeline;
