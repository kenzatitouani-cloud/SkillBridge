import React, { useCallback, useEffect, useState } from 'react';
import { useRouter } from 'expo-router';

import {
  ActivityIndicator,
  FlatList,
  Keyboard,
  Pressable,
  RefreshControl,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';

import { getProjects, Project } from '@/lib/auth';

const COLORS = {
  background: '#F5F7FF',
  white: '#FFFFFF',
  primary: '#648FF0',
  secondary: '#8870E6',
  text: '#20243A',
  muted: '#858BA3',
  border: '#E8EAF4',
  success: '#16865B',
  successBg: '#E7F8F0',
  danger: '#C64D5A',
};

export default function ExploreScreen() {
  const router = useRouter();
  const [projects, setProjects] = useState<Project[]>([]);
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState('');

  const loadProjects = useCallback(async (term = '') => {
    try {
      setError('');
      const result = await getProjects(term);
      setProjects(result);
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : 'Impossible de charger les projets.'
      );
    } finally {
      setLoading(false);
      setRefreshing(false);
    }
  }, []);

  useEffect(() => {
    loadProjects();
  }, [loadProjects]);

  const handleSearch = () => {
    Keyboard.dismiss();
    setLoading(true);
    loadProjects(search);
  };

  const handleRefresh = () => {
    setRefreshing(true);
    loadProjects(search);
  };

  const renderProject = ({ item }: { item: Project }) => {
    const isOpen = item.status?.toLowerCase() === 'open';

    return (
      <Pressable
        style={styles.projectCard}
        onPress={() =>
          router.push({
            pathname: '/project-details',
            params: { id: String(item.projectId) },
          })
        }
      >
        <View style={styles.cardHeader}>
          <View style={styles.projectIcon}>
            <Text style={styles.projectIconText}>
              {item.title?.charAt(0)?.toUpperCase() || 'P'}
            </Text>
          </View>

          <View style={styles.headerInfo}>
            <Text style={styles.projectTitle} numberOfLines={2}>
              {item.title}
            </Text>

            <Text style={styles.projectDate}>
              PubliÃƒÂ© le {formatDate(item.createdAt)}
            </Text>
          </View>

          <View
            style={[
              styles.statusBadge,
              isOpen ? styles.openBadge : styles.closedBadge,
            ]}
          >
            <Text
              style={[
                styles.statusText,
                isOpen ? styles.openText : styles.closedText,
              ]}
            >
              {item.status || 'Inconnu'}
            </Text>
          </View>
        </View>

        <Text style={styles.description} numberOfLines={4}>
          {item.description}
        </Text>

        {item.skills && item.skills.length > 0 && (
          <View style={styles.skillsSection}>
            <Text style={styles.sectionLabel}>CompÃƒÂ©tences recherchÃƒÂ©es</Text>

            <View style={styles.skillsContainer}>
              {item.skills.map((skill) => (
                <View
                  key={skill.skillId}
                  style={styles.skillBadge}
                >
                  <Text style={styles.skillText}>{skill.name}</Text>
                </View>
              ))}
            </View>
          </View>
        )}

        <View style={styles.divider} />

        <View style={styles.ownerSection}>
          <View style={styles.ownerAvatar}>
            <Text style={styles.ownerAvatarText}>
              {item.owner?.fullName?.charAt(0)?.toUpperCase() || '?'}
            </Text>
          </View>

          <View style={styles.ownerInfo}>
            <Text style={styles.ownerLabel}>ProposÃƒÂ© par</Text>
            <Text style={styles.ownerName}>
              {item.owner?.fullName || 'PropriÃƒÂ©taire inconnu'}
            </Text>
            {!!item.owner?.location && (
              <Text style={styles.ownerLocation}>
                {item.owner.location}
              </Text>
            )}
          </View>
        </View>

        {item.deadline && (
          <View style={styles.deadlineContainer}>
            <Text style={styles.deadlineLabel}>Date limite :</Text>
            <Text style={styles.deadlineValue}>
              {formatDate(item.deadline)}
            </Text>
          </View>
        )}
      </Pressable>
    );
  };

  return (
    <View style={styles.container}>
      <FlatList
        data={projects}
        keyExtractor={(item) => String(item.projectId)}
        renderItem={renderProject}
        contentContainerStyle={styles.listContent}
        showsVerticalScrollIndicator={false}
        refreshControl={
          <RefreshControl
            refreshing={refreshing}
            onRefresh={handleRefresh}
            tintColor={COLORS.primary}
          />
        }
        ListHeaderComponent={
          <View>
            <View style={styles.heading}>
              <Text style={styles.eyebrow}>SKILLBRIDGE</Text>
              <Text style={styles.title}>Explorer les projets</Text>
              <Text style={styles.subtitle}>
                DÃƒÂ©couvre des opportunitÃƒÂ©s et trouve des projets qui
                correspondent ÃƒÂ  tes compÃƒÂ©tences.
              </Text>
            </View>

            <View style={styles.searchContainer}>
              <TextInput
                style={styles.searchInput}
                placeholder="Rechercher un projet..."
                placeholderTextColor={COLORS.muted}
                value={search}
                onChangeText={setSearch}
                returnKeyType="search"
                onSubmitEditing={handleSearch}
              />

              <Pressable
                style={styles.searchButton}
                onPress={handleSearch}
              >
                <Text style={styles.searchButtonText}>Rechercher</Text>
              </Pressable>
            </View>

            <View style={styles.resultsHeader}>
              <Text style={styles.resultsTitle}>Projets disponibles</Text>
              {!loading && (
                <Text style={styles.resultsCount}>
                  {projects.length} projet(s)
                </Text>
              )}
            </View>

            {error !== '' && (
              <View style={styles.errorBox}>
                <Text style={styles.errorText}>{error}</Text>

                <Pressable
                  onPress={() => {
                    setLoading(true);
                    loadProjects(search);
                  }}
                >
                  <Text style={styles.retryText}>RÃƒÂ©essayer</Text>
                </Pressable>
              </View>
            )}

            {loading && projects.length === 0 && (
              <View style={styles.loadingContainer}>
                <ActivityIndicator
                  size="large"
                  color={COLORS.primary}
                />
                <Text style={styles.loadingText}>
                  Chargement des projets...
                </Text>
              </View>
            )}
          </View>
        }
        ListEmptyComponent={!loading && !error ? <View style={styles.emptyContainer}>
              <Text style={styles.emptyIcon}>Ã¢Å’â€¢</Text>
              <Text style={styles.emptyTitle}>
                Aucun projet trouvÃƒÂ©
              </Text>
              <Text style={styles.emptyText}>
                Essaie avec un autre mot-clÃƒÂ© ou actualise la liste.
              </Text>
            </View> : undefined}
        ListFooterComponent={
          <View style={styles.footer}>
            <Text style={styles.footerText}>
              SkillBridge Ã‚Â· Connecter les talents aux projets
            </Text>
          </View>
        }
      />
    </View>
  );
}

function formatDate(value?: string | null) {
  if (!value) return 'Non dÃƒÂ©finie';

  const date = new Date(value);

  if (Number.isNaN(date.getTime())) return 'Non dÃƒÂ©finie';

  return date.toLocaleDateString('fr-FR');
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: COLORS.background,
  },
  listContent: {
    paddingHorizontal: 20,
    paddingTop: 24,
    paddingBottom: 40,
  },
  heading: {
    marginBottom: 22,
  },
  eyebrow: {
    color: COLORS.secondary,
    fontSize: 12,
    fontWeight: '800',
    letterSpacing: 2,
    marginBottom: 8,
  },
  title: {
    color: COLORS.text,
    fontSize: 27,
    fontWeight: '800',
    marginBottom: 9,
  },
  subtitle: {
    color: COLORS.muted,
    fontSize: 14,
    lineHeight: 21,
  },
  searchContainer: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 9,
    marginBottom: 27,
  },
  searchInput: {
    flex: 1,
    height: 49,
    backgroundColor: COLORS.white,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: 13,
    paddingHorizontal: 14,
    color: COLORS.text,
    fontSize: 14,
  },
  searchButton: {
    height: 49,
    paddingHorizontal: 15,
    borderRadius: 13,
    backgroundColor: COLORS.primary,
    justifyContent: 'center',
    alignItems: 'center',
  },
  searchButtonText: {
    color: COLORS.white,
    fontWeight: '700',
    fontSize: 13,
  },
  resultsHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: 15,
  },
  resultsTitle: {
    color: COLORS.text,
    fontSize: 18,
    fontWeight: '800',
  },
  resultsCount: {
    color: COLORS.muted,
    fontSize: 12,
    fontWeight: '600',
  },
  projectCard: {
    backgroundColor: COLORS.white,
    borderRadius: 18,
    padding: 17,
    marginBottom: 15,
    borderWidth: 1,
    borderColor: COLORS.border,
  },
  cardHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    marginBottom: 15,
  },
  projectIcon: {
    width: 43,
    height: 43,
    borderRadius: 13,
    backgroundColor: '#EEF0FF',
    justifyContent: 'center',
    alignItems: 'center',
    marginRight: 11,
  },
  projectIconText: {
    color: COLORS.secondary,
    fontSize: 20,
    fontWeight: '800',
  },
  headerInfo: {
    flex: 1,
    marginRight: 7,
  },
  projectTitle: {
    color: COLORS.text,
    fontSize: 16,
    fontWeight: '800',
  },
  projectDate: {
    color: COLORS.muted,
    fontSize: 11,
    marginTop: 4,
  },
  statusBadge: {
    paddingHorizontal: 9,
    paddingVertical: 5,
    borderRadius: 20,
  },
  openBadge: {
    backgroundColor: COLORS.successBg,
  },
  closedBadge: {
    backgroundColor: '#F0F0F4',
  },
  statusText: {
    fontSize: 10,
    fontWeight: '800',
  },
  openText: {
    color: COLORS.success,
  },
  closedText: {
    color: COLORS.muted,
  },
  description: {
    color: '#626982',
    fontSize: 13,
    lineHeight: 21,
  },
  skillsSection: {
    marginTop: 17,
  },
  sectionLabel: {
    color: COLORS.text,
    fontSize: 12,
    fontWeight: '700',
    marginBottom: 9,
  },
  skillsContainer: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 7,
  },
  skillBadge: {
    backgroundColor: '#F0EEFF',
    paddingHorizontal: 11,
    paddingVertical: 6,
    borderRadius: 8,
  },
  skillText: {
    color: COLORS.secondary,
    fontSize: 11,
    fontWeight: '700',
  },
  divider: {
    height: 1,
    backgroundColor: COLORS.border,
    marginVertical: 16,
  },
  ownerSection: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  ownerAvatar: {
    width: 37,
    height: 37,
    borderRadius: 20,
    backgroundColor: '#E7EDFF',
    justifyContent: 'center',
    alignItems: 'center',
    marginRight: 10,
  },
  ownerAvatarText: {
    color: COLORS.primary,
    fontSize: 16,
    fontWeight: '800',
  },
  ownerInfo: {
    flex: 1,
  },
  ownerLabel: {
    color: COLORS.muted,
    fontSize: 10,
  },
  ownerName: {
    color: COLORS.text,
    fontSize: 13,
    fontWeight: '700',
    marginTop: 2,
  },
  ownerLocation: {
    color: COLORS.muted,
    fontSize: 11,
    marginTop: 2,
  },
  deadlineContainer: {
    flexDirection: 'row',
    marginTop: 13,
    gap: 5,
  },
  deadlineLabel: {
    color: COLORS.muted,
    fontSize: 11,
  },
  deadlineValue: {
    color: COLORS.text,
    fontSize: 11,
    fontWeight: '700',
  },
  loadingContainer: {
    alignItems: 'center',
    paddingVertical: 35,
  },
  loadingText: {
    color: COLORS.muted,
    fontSize: 13,
    marginTop: 12,
  },
  errorBox: {
    backgroundColor: '#FFF0F1',
    borderRadius: 12,
    padding: 15,
    marginBottom: 15,
  },
  errorText: {
    color: COLORS.danger,
    fontSize: 13,
  },
  retryText: {
    color: COLORS.primary,
    fontWeight: '800',
    marginTop: 10,
  },
  emptyContainer: {
    alignItems: 'center',
    paddingVertical: 38,
  },
  emptyIcon: {
    color: COLORS.secondary,
    fontSize: 38,
    marginBottom: 10,
  },
  emptyTitle: {
    color: COLORS.text,
    fontSize: 17,
    fontWeight: '800',
  },
  emptyText: {
    color: COLORS.muted,
    fontSize: 13,
    textAlign: 'center',
    marginTop: 8,
    lineHeight: 20,
  },
  footer: {
    alignItems: 'center',
    paddingTop: 15,
  },
  footerText: {
    color: COLORS.muted,
    fontSize: 10,
  },
});
