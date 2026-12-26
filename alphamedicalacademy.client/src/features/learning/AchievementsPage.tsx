import { useEffect, useState } from 'react';
import { Check, Trophy } from 'lucide-react';
import { useAuth } from '../../features/auth/authContext';
import { useSeo } from '../../features/public/useSeo';
import { getAllAchievements, getMyAchievements, evaluateAchievements, type AchievementResponse, type EarnedAchievementResponse } from './progressApi';
import './AchievementsPage.css';

export function AchievementsPage() {
  useSeo({
    title: 'Achievements — Alpha Medical Academy',
    description: 'Track your learning achievements and milestones.',
    canonicalPath: '/student/achievements',
  });

  useAuth();
  const [allAchievements, setAllAchievements] = useState<AchievementResponse[]>([]);
  const [myAchievements, setMyAchievements] = useState<EarnedAchievementResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [evaluating, setEvaluating] = useState(false);

  const loadData = async () => {
    try {
      const [all, mine] = await Promise.all([getAllAchievements(), getMyAchievements()]);
      setAllAchievements(all);
      setMyAchievements(mine);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load achievements');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadData();
  }, []);

  const handleEvaluate = async () => {
    setEvaluating(true);
    try {
      const earned = await evaluateAchievements();
      setMyAchievements(earned);
    } catch (err) {
      console.error('Failed to evaluate achievements:', err);
    } finally {
      setEvaluating(false);
    }
  };

  const totalXP = myAchievements.reduce((sum, a) => sum + a.xpReward, 0);

  if (loading) return <div className="achievements-loading">Loading achievements…</div>;
  if (error) return <div className="achievements-error" role="alert">{error}</div>;

  return (
    <section className="achievements-page">
      <header className="page-header">
        <h1>Achievements</h1>
        <p>Track your learning milestones and earn recognition for your progress.</p>
        <div className="achievements-stats">
          <div className="stat"><span>{myAchievements.length}</span> / {allAchievements.length} unlocked</div>
          <div className="stat xp">{totalXP} XP</div>
        </div>
        <button className="button button-primary" onClick={handleEvaluate} disabled={evaluating}>
          {evaluating ? 'Evaluating…' : 'Check for new achievements'}
        </button>
      </header>

      <div className="achievements-grid">
        {allAchievements.map(achievement => {
          const earned = myAchievements.find(m => m.achievementId === achievement.id);
          return (
            <article key={achievement.id} className={`achievement-card ${earned ? 'earned' : 'locked'}`}>
              <div className="achievement-icon">
                {achievement.iconUrl ? <img src={achievement.iconUrl} alt="" /> : <Trophy size={36} aria-hidden="true" />}
              </div>
              <div className="achievement-content">
                <h3>{achievement.title}</h3>
                <p className="achievement-description">{achievement.description}</p>
                <div className="achievement-meta">
                  <span className="category">{achievement.category}</span>
                  <span className="xp">+{achievement.xpReward} XP</span>
                </div>
              </div>
              {earned && (
                <div className="earned-badge">
                  <span><Check size={14} aria-hidden="true" /> Earned</span>
                  <time dateTime={earned.earnedAtUtc}>{new Date(earned.earnedAtUtc).toLocaleDateString()}</time>
                </div>
              )}
            </article>
          );
        })}
      </div>
    </section>
  );
}