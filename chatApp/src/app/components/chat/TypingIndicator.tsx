import { motion } from 'motion/react';

interface TypingIndicatorProps {
  text?: string;
}

export default function TypingIndicator({ text }: TypingIndicatorProps) {
  return (
    <motion.div
      initial={{ opacity: 0, y: 10 }}
      animate={{ opacity: 1, y: 0 }}
      exit={{ opacity: 0, y: 10 }}
      className="flex gap-3"
    >
      <div className="flex-shrink-0 w-8 h-8" />
      <div className="bg-secondary px-4 py-3 rounded-2xl rounded-bl-md shadow-sm">
        {text && <p className="text-xs text-muted-foreground mb-1">{text}</p>}
        <div className="flex gap-1">
          {[0, 1, 2].map((i) => (
            <motion.div
              key={i}
              animate={{
                y: [0, -8, 0],
              }}
              transition={{
                duration: 0.6,
                repeat: Infinity,
                delay: i * 0.15,
              }}
              className="w-2 h-2 bg-muted-foreground rounded-full"
            />
          ))}
        </div>
      </div>
    </motion.div>
  );
}
